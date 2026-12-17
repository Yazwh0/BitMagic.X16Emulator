using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;

namespace BitMagic.X16Emulator;

public sealed class VideoRecorderOptions
{
    // whole number scale, nearest neighbour, done by ffmpeg. 2 keeps pixel art crisp after compression.
    public int Scale { get; init; } = 2;

    // when ffmpeg can't keep up: false repeats the last frame (the emulator isn't slowed), true waits for it
    public bool Lossless { get; init; }

    // ffmpeg executable, null to find it on the PATH
    public string? FfmpegPath { get; init; }

    // frames waiting to be encoded before Lossless decides what happens. Each one is about 7MB, only allocated if needed.
    public int MaxQueuedFrames { get; init; } = 60;
}

public sealed class VideoRecordingResult
{
    public required string Path { get; init; }
    public bool Success { get; init; }
    public string? Error { get; init; }
    public long Frames { get; init; }
    public long RepeatedFrames { get; init; }
    public double Seconds { get; init; }
}

// Records the emulator's display and audio to an MP4.
//
// The emulator thread does as little as possible: at the end of each frame (Emulator.FrameDone) it copies the visible
// part of the six display layers and the frame's audio into pooled buffers and queues them. A worker thread blends the
// layers, pipes the frames to ffmpeg and writes the audio to a WAV. Stopping hands the rest to the worker, which drains
// the queue and muxes the two into the MP4, so nobody waits on the encoder.
//
// Everything is in emulated time: one video frame per VERA frame, and the audio written during it, so they stay in
// step whatever speed the emulator runs at. Nothing is recorded while it's stopped. The recording starts at the first
// frame boundary after it's created.
public sealed class VideoRecorder
{
    public const int Width = 640;
    public const int Height = 480;
    public const string FrameRate = "25000000/420000"; // 25MHz / (800 * 525), 59.52fps
    public const double FramesPerSecond = 25_000_000.0 / 420_000.0;

    private const int FullWidth = 800;
    private const int FullHeight = 525;
    private const int Layers = 6; // the debug layer, the 7th, isn't what the hardware would show
    private const int LayerSize = Width * Height * 4;
    private const int AudioBytesPerFrame = 4; // 16 bit stereo
    private const uint AudioBufferFrames = Emulator.AudioOutputSize / AudioBytesPerFrame;

    private readonly Emulator _emulator;
    private readonly VideoRecorderOptions _options;
    private readonly string _videoTemp;
    private readonly string _audioTemp;
    private readonly Process _ffmpeg;
    private readonly Stream _ffmpegInput;
    private readonly FileStream _wav;
    private readonly BlockingCollection<QueuedFrame> _queue = new();
    private readonly BlockingCollection<byte[]> _free = new();
    private readonly object _addLock = new();
    private readonly Thread _worker;
    private readonly TaskCompletionSource<VideoRecordingResult> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Queue<string> _ffmpegErrors = new();

    private int _allocated;
    private uint? _lastAudio;
    private volatile bool _stopping;
    private long _frames;
    private long _repeated;
    private long _audioBytes;
    private volatile Exception? _error;

    public string Path { get; }
    public long Frames => Interlocked.Read(ref _frames);
    public long RepeatedFrames => Interlocked.Read(ref _repeated);
    public double Seconds => Frames / FramesPerSecond;
    public bool Stopping => _stopping;

    // completes when the MP4 is finished (or has failed), after Stop
    public Task<VideoRecordingResult> Completion => _completion.Task;

    private readonly record struct QueuedFrame(byte[]? Layers, byte[] Audio, int AudioLength);

    public VideoRecorder(Emulator emulator, string path, VideoRecorderOptions? options = null)
    {
        _emulator = emulator;
        _options = options ?? new VideoRecorderOptions();
        Path = System.IO.Path.GetFullPath(path);

        if (_options.Scale < 1 || _options.Scale > 8)
            throw new ArgumentException("Scale must be from 1 to 8.", nameof(options));

        _videoTemp = Path + ".video.mkv";
        _audioTemp = Path + ".audio.wav";

        _wav = new FileStream(_audioTemp, FileMode.Create, FileAccess.Write, FileShare.Read);
        WavFile.WriteHeader(_wav, 0);

        try
        {
            _ffmpeg = StartFfmpeg(VideoArguments(), redirectInput: true);
        }
        catch
        {
            _wav.Dispose();
            TryDelete(_audioTemp);
            throw;
        }

        _ffmpegInput = _ffmpeg.StandardInput.BaseStream;

        _worker = new Thread(Run) { Name = "Video Recorder", IsBackground = true };
        _worker.Start();

        _emulator.FrameDone += OnFrameDone;
    }

    // Stops taking frames straight away. The worker finishes the file in the background, see Completion.
    public Task<VideoRecordingResult> Stop()
    {
        lock (_addLock)
        {
            if (!_stopping)
            {
                _stopping = true;
                _emulator.FrameDone -= OnFrameDone;
                _queue.CompleteAdding();
            }
        }

        return Completion;
    }

    // on the emulator thread, inside the core
    private void OnFrameDone(Emulator emulator)
    {
        lock (_addLock)
        {
            if (_stopping)
                return;

            var write = emulator.AudioWrite;

            // the first boundary is where the recording starts, there's no complete frame before it
            if (_lastAudio == null)
            {
                _lastAudio = write;
                return;
            }

            var audio = CopyAudio(emulator, _lastAudio.Value, write, out var audioLength);
            _lastAudio = write;

            var layers = TakeBuffer();
            if (layers != null)
                CopyLayers(emulator, layers);

            _queue.Add(new QueuedFrame(layers, audio, audioLength));
        }
    }

    private byte[]? TakeBuffer()
    {
        if (_free.TryTake(out var buffer))
            return buffer;

        if (_allocated < _options.MaxQueuedFrames)
        {
            _allocated++;
            return GC.AllocateUninitializedArray<byte>(LayerSize * Layers);
        }

        if (!_options.Lossless || _error != null)
            return null; // repeat the last frame rather than wait

        return _free.Take(); // wait for the worker to catch up
    }

    private static unsafe void CopyLayers(Emulator emulator, byte[] layers)
    {
        var display = (byte*)emulator.DisplayPtr;

        fixed (byte* dest = layers)
        {
            for (var layer = 0; layer < Layers; layer++)
            {
                var src = display + layer * FullWidth * FullHeight * 4;
                var dst = dest + layer * LayerSize;

                for (var y = 0; y < Height; y++)
                    Buffer.MemoryCopy(src + y * FullWidth * 4, dst + y * Width * 4, Width * 4, Width * 4);
            }
        }
    }

    private static unsafe byte[] CopyAudio(Emulator emulator, uint from, uint to, out int length)
    {
        var frames = (to + AudioBufferFrames - from) % AudioBufferFrames;
        length = (int)(frames * AudioBytesPerFrame);
        var audio = System.Buffers.ArrayPool<byte>.Shared.Rent(Math.Max(length, 1));

        var ring = (byte*)emulator.AudioOutputPtr;
        var first = Math.Min(frames, AudioBufferFrames - from);

        new ReadOnlySpan<byte>(ring + from * AudioBytesPerFrame, (int)(first * AudioBytesPerFrame)).CopyTo(audio);
        if (first < frames)
            new ReadOnlySpan<byte>(ring, (int)((frames - first) * AudioBytesPerFrame)).CopyTo(audio.AsSpan((int)(first * AudioBytesPerFrame)));

        return audio;
    }

    private void Run()
    {
        var rgb = new byte[Width * Height * 3]; // black until the first frame arrives
        var sinceHeader = Stopwatch.StartNew();

        foreach (var frame in _queue.GetConsumingEnumerable())
        {
            try
            {
                if (_error == null)
                {
                    if (frame.Layers != null)
                        Composite(frame.Layers, rgb);
                    else
                        Interlocked.Increment(ref _repeated);

                    _ffmpegInput.Write(rgb);
                    _wav.Write(frame.Audio, 0, frame.AudioLength);
                    _audioBytes += frame.AudioLength;
                    Interlocked.Increment(ref _frames);

                    // keep the sizes current, so the WAV is usable if X16D dies mid-recording
                    if (sinceHeader.ElapsedMilliseconds > 1000)
                    {
                        WavFile.WriteHeader(_wav, _audioBytes);
                        sinceHeader.Restart();
                    }
                }
            }
            catch (Exception e)
            {
                // most likely ffmpeg has gone; carry on draining so the emulator never waits on a buffer
                _error ??= e;
            }
            finally
            {
                if (frame.Layers != null)
                    _free.Add(frame.Layers);
                System.Buffers.ArrayPool<byte>.Shared.Return(frame.Audio);
            }
        }

        _completion.TrySetResult(Finish());
    }

    // the layers blended in compositing order, as X16E's window and getScreen do
    private static unsafe void Composite(byte[] layers, byte[] rgb)
    {
        fixed (byte* src = layers)
        fixed (byte* dst = rgb)
        {
            var pixels = Width * Height;
            for (var i = 0; i < pixels; i++)
            {
                int r = 0, g = 0, b = 0;

                for (var layer = 0; layer < Layers; layer++)
                {
                    var p = src + layer * LayerSize + i * 4;
                    var a = p[3];

                    if (a == 0)
                        continue;

                    if (a == 0xff)
                    {
                        r = p[0]; g = p[1]; b = p[2];
                        continue;
                    }

                    r = (p[0] * a + r * (255 - a) + 127) / 255;
                    g = (p[1] * a + g * (255 - a) + 127) / 255;
                    b = (p[2] * a + b * (255 - a) + 127) / 255;
                }

                var d = dst + i * 3;
                d[0] = (byte)r;
                d[1] = (byte)g;
                d[2] = (byte)b;
            }
        }
    }

    private VideoRecordingResult Finish()
    {
        string? error = _error?.Message;

        try
        {
            WavFile.WriteHeader(_wav, _audioBytes);
        }
        catch (Exception e)
        {
            error ??= e.Message;
        }
        _wav.Dispose();

        try
        {
            _ffmpegInput.Dispose();
        }
        catch (IOException)
        {
            // ffmpeg already closed its end, its exit code says why
        }

        if (!_ffmpeg.WaitForExit(TimeSpan.FromMinutes(2)))
        {
            try { _ffmpeg.Kill(); } catch { }
            error ??= "ffmpeg didn't finish encoding.";
        }
        else if (_ffmpeg.ExitCode != 0)
        {
            error ??= $"ffmpeg failed encoding the video: {FfmpegErrors()}";
        }

        // stopped before a whole frame had been drawn: nothing to keep
        var empty = error == null && Frames == 0;
        if (empty)
            error = "Nothing was recorded, it was stopped before a whole frame was drawn.";

        if (error == null && !empty)
        {
            try
            {
                using var mux = StartFfmpeg(MuxArguments(), redirectInput: false);
                if (!mux.WaitForExit(TimeSpan.FromMinutes(5)))
                {
                    try { mux.Kill(); } catch { }
                    error = "ffmpeg didn't finish writing the MP4.";
                }
                else if (mux.ExitCode != 0)
                {
                    error = $"ffmpeg failed writing the MP4: {FfmpegErrors()}";
                }
            }
            catch (Exception e)
            {
                error = e.Message;
            }
        }

        // the separate video and audio are kept if anything went wrong, so nothing's lost
        if (error == null || empty)
        {
            TryDelete(_videoTemp);
            TryDelete(_audioTemp);
        }
        else if (Frames > 0)
        {
            error += $" The video and audio are in {System.IO.Path.GetFileName(_videoTemp)} and {System.IO.Path.GetFileName(_audioTemp)}.";
        }

        _ffmpeg.Dispose();

        return new VideoRecordingResult
        {
            Path = Path,
            Success = error == null,
            Error = error,
            Frames = Frames,
            RepeatedFrames = RepeatedFrames,
            Seconds = Seconds
        };
    }

    private string[] VideoArguments()
    {
        var args = new List<string>
        {
            "-hide_banner", "-loglevel", "error", "-y",
            "-f", "rawvideo", "-pixel_format", "rgb24", "-video_size", $"{Width}x{Height}", "-framerate", FrameRate,
            "-i", "-"
        };

        if (_options.Scale != 1)
            args.AddRange(["-vf", $"scale={Width * _options.Scale}:{Height * _options.Scale}:flags=neighbor"]);

        // matroska, as it's still readable if it's cut short
        args.AddRange(["-c:v", "libx264", "-preset", "veryfast", "-crf", "16", "-pix_fmt", "yuv420p", "-f", "matroska", _videoTemp]);
        return args.ToArray();
    }

    // -nostdin: ffmpeg reads its stdin for keyboard commands, and X16D's stdin is the debug adapter's channel
    private string[] MuxArguments() =>
    [
        "-nostdin", "-hide_banner", "-loglevel", "error", "-y",
        "-i", _videoTemp, "-i", _audioTemp,
        "-map", "0:v", "-map", "1:a",
        "-c:v", "copy", "-c:a", "aac", "-b:a", "192k", "-ar", "48000",
        "-movflags", "+faststart",
        Path
    ];

    private Process StartFfmpeg(string[] arguments, bool redirectInput)
    {
        // stdin is always redirected, never inherited: X16D's own stdin is the debug adapter's channel
        var info = new ProcessStartInfo(_options.FfmpegPath ?? "ffmpeg")
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            CreateNoWindow = true
        };

        foreach (var arg in arguments)
            info.ArgumentList.Add(arg);

        Process? process;
        try
        {
            process = Process.Start(info);
        }
        catch (Win32Exception e)
        {
            throw new InvalidOperationException(_options.FfmpegPath == null
                ? "Video recording needs ffmpeg, which wasn't found on the PATH. Install it, or set ffmpegPath."
                : $"Couldn't start ffmpeg at '{_options.FfmpegPath}': {e.Message}", e);
        }

        if (process == null)
            throw new InvalidOperationException("Couldn't start ffmpeg.");

        if (!redirectInput)
            process.StandardInput.Close();

        process.ErrorDataReceived += (_, e) =>
        {
            if (string.IsNullOrWhiteSpace(e.Data))
                return;
            lock (_ffmpegErrors)
            {
                _ffmpegErrors.Enqueue(e.Data);
                if (_ffmpegErrors.Count > 10)
                    _ffmpegErrors.Dequeue();
            }
        };
        process.OutputDataReceived += (_, _) => { };
        process.BeginErrorReadLine();
        process.BeginOutputReadLine();

        return process;
    }

    private string FfmpegErrors()
    {
        lock (_ffmpegErrors)
            return _ffmpegErrors.Count == 0 ? "no details" : string.Join(" ", _ffmpegErrors);
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}

// 16 bit stereo at the emulator's output rate, as AudioRecorder writes
internal static class WavFile
{
    public const int SampleRate = AudioRecorder.SampleRate;
    private const int Channels = 2;
    private const int BitsPerSample = 16;
    private const int BytesPerFrame = Channels * BitsPerSample / 8;
    public const int HeaderSize = 44;

    public static void WriteHeader(Stream stream, long dataSize)
    {
        var size = (uint)Math.Min(dataSize, uint.MaxValue - HeaderSize);
        Span<byte> header = stackalloc byte[HeaderSize];

        "RIFF"u8.CopyTo(header);
        BitConverter.TryWriteBytes(header[4..], size + HeaderSize - 8);
        "WAVE"u8.CopyTo(header[8..]);
        "fmt "u8.CopyTo(header[12..]);
        BitConverter.TryWriteBytes(header[16..], 16);
        BitConverter.TryWriteBytes(header[20..], (ushort)1);
        BitConverter.TryWriteBytes(header[22..], (ushort)Channels);
        BitConverter.TryWriteBytes(header[24..], SampleRate);
        BitConverter.TryWriteBytes(header[28..], SampleRate * BytesPerFrame);
        BitConverter.TryWriteBytes(header[32..], (ushort)BytesPerFrame);
        BitConverter.TryWriteBytes(header[34..], (ushort)BitsPerSample);
        "data"u8.CopyTo(header[36..]);
        BitConverter.TryWriteBytes(header[40..], size);

        var position = stream.Position;
        stream.Position = 0;
        stream.Write(header);
        stream.Position = Math.Max(position, HeaderSize);
        stream.Flush();
    }
}
