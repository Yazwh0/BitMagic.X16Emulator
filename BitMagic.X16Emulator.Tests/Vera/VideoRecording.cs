using System.Diagnostics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class VideoRecording
{
    // changes the background colour every frame so the video has something in it
    private const string Program = @"
                .machine CommanderX16R40
                .org $810
                lda #01
                sta IEN
                cli
        .loop:
                jmp loop
                .org $900
                inc $02
                lda $02
                sta DATA0
                lda #01
                sta ISR
                rti";

    private static bool HaveFfmpeg()
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo("ffmpeg", "-version") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true });
            p!.StandardOutput.ReadToEnd();
            p.WaitForExit();
            return p.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    private static Emulator Create()
    {
        var emulator = new Emulator();
        emulator.InterruptHit = InterruptSource.None;
        emulator.InterruptMask = InterruptSource.None;
        emulator.RomBank[0x3ffe] = 0x00;
        emulator.RomBank[0x3fff] = 0x09;
        emulator.Vera.Data0_Address = 0x1fa00; // palette entry 0, the background
        return emulator;
    }

    [TestMethod]
    public async Task Records_An_Mp4()
    {
        if (!HaveFfmpeg())
            Assert.Inconclusive("ffmpeg isn't on the PATH.");

        using var emulator = Create();
        var path = Path.Combine(Path.GetTempPath(), $"bm_video_{Guid.NewGuid():N}.mp4");

        try
        {
            var recorder = new VideoRecorder(emulator, path, new VideoRecorderOptions { Lossless = true });
            emulator.Vera.Frame_Count_Breakpoint = 30;

            await X16TestHelper.Emulate(Program, emulator, expectedResult: Emulator.EmulatorResult.Breakpoint);

            var result = await recorder.Stop().WaitAsync(TimeSpan.FromSeconds(60));

            Assert.IsTrue(result.Success, result.Error);
            Assert.AreEqual(29, result.Frames); // the first vsync is where it starts
            Assert.AreEqual(0, result.RepeatedFrames);
            Assert.IsTrue(new FileInfo(path).Length > 1000, "The MP4 should have something in it.");
            Assert.IsFalse(File.Exists(path + ".video.mkv"), "The temporary video should be removed.");
            Assert.IsFalse(File.Exists(path + ".audio.wav"), "The temporary audio should be removed.");
        }
        finally
        {
            File.Delete(path);
            File.Delete(path + ".video.mkv");
            File.Delete(path + ".audio.wav");
        }
    }

    [TestMethod]
    public async Task Stops_Taking_Frames_When_Stopped()
    {
        if (!HaveFfmpeg())
            Assert.Inconclusive("ffmpeg isn't on the PATH.");

        using var emulator = Create();
        var path = Path.Combine(Path.GetTempPath(), $"bm_video_{Guid.NewGuid():N}.mp4");

        try
        {
            var recorder = new VideoRecorder(emulator, path, new VideoRecorderOptions { Lossless = true, Scale = 1 });
            emulator.Vera.Frame_Count_Breakpoint = 10;
            await X16TestHelper.Emulate(Program, emulator, expectedResult: Emulator.EmulatorResult.Breakpoint);

            var stopping = recorder.Stop();

            // runs on, but none of this is recorded
            emulator.Vera.Frame_Count_Breakpoint = 20;
            Assert.AreEqual(Emulator.EmulatorResult.Breakpoint, emulator.EmulateWithTimeout());

            var result = await stopping.WaitAsync(TimeSpan.FromSeconds(60));
            Assert.IsTrue(result.Success, result.Error);
            Assert.AreEqual(9, result.Frames);
        }
        finally
        {
            File.Delete(path);
            File.Delete(path + ".video.mkv");
            File.Delete(path + ".audio.wav");
        }
    }

    [TestMethod]
    public void Missing_Ffmpeg_Is_A_Clear_Error()
    {
        using var emulator = Create();
        var path = Path.Combine(Path.GetTempPath(), $"bm_video_{Guid.NewGuid():N}.mp4");

        var e = Assert.ThrowsException<InvalidOperationException>(() =>
            new VideoRecorder(emulator, path, new VideoRecorderOptions { FfmpegPath = Path.Combine(Path.GetTempPath(), "no-such-ffmpeg.exe") }));

        StringAssert.Contains(e.Message, "no-such-ffmpeg");
        Assert.IsFalse(File.Exists(path + ".audio.wav"));
    }
}
