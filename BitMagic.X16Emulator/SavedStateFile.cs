using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BitMagic.X16Emulator;

/// <summary>
/// Reads and writes a SavedState as a file, so a snapshot can be kept or used by other tools.
///
/// The file is a zip:
///   snapshot.json      SnapshotFileInfo: what it is, when it was taken, the ROM it was taken with, the files below,
///                      and the VERA registers
///   cpu_state.bin      the emulator's CpuState struct, only meaningful to the same build of the emulator
///   memory/[name].bin  each memory area, as raw bytes. The first is the CPU's registers, named after the CPU
///                      (cpu_65c02.bin). The instruction history (history.bin) is only included if asked
///                      for, it's 256MB by default; without it a restore starts with an empty history. The useful ones outside the emulator are ram.bin (the 64K the
///                      CPU sees, including the I/O area) and vram.bin (the 128K of VRAM, with the palette at $1FA00 and
///                      the sprite attributes at $1FC00 in VERA's own format). palette.bin and sprites.bin are the
///                      emulator's decoded copies.
///   anything else      extra files from whoever saved it, such as the debugger's screen.png
/// </summary>
public static class SavedStateFile
{
    public const string Format = "bitmagic-snapshot";
    // 2: CpuState gained FrameDone at the end, version 1 files are padded on read
    // 3: CpuState gained Vera_Reset_End at the end, older files are padded on read
    // 4: the CPU's registers moved out of CpuState to a memory area of their own, older files are converted on read
    public const int Version = 4;

    // CpuState as it was in version 3, and what was missing from the end of it before then. Zeros are fine for that:
    // FrameDone is host owned, and a Vera_Reset_End of 0 is VERA not resetting
    private const int StateSizeV3 = 1581;
    private static int StateSize(int version) => version switch
    {
        1 => StateSizeV3 - sizeof(ulong) * 2,   // FrameDone, Vera_Reset_End
        2 => StateSizeV3 - sizeof(ulong),       // Vera_Reset_End
        _ => StateSizeV3
    };

    // Where version 4 changed CpuState. The registers are in the same order in the CPU's own state (Cpu65c02)
    private const int CpuRoutinesV4 = 280;      // CpuPtr to Loop_Stack were added here
    private const int CpuRoutinesSizeV4 = 56;
    private const int RegistersV3 = 1120;       // Pc to InterruptDisable were here, now Cpu_Type to Cpu_Repeating
    private const int RegistersSizeV3 = 14;
    private const int CpuTypeSizeV4 = 6;

    // the state from before version 4 as it is now, and the 65C02's registers from it
    private static (byte[] State, byte[] Registers) SplitCpu(byte[] old) =>
    (
        [
            .. old.AsSpan(0, CpuRoutinesV4),
            .. new byte[CpuRoutinesSizeV4],
            .. old.AsSpan(CpuRoutinesV4, RegistersV3 - CpuRoutinesV4),
            .. new byte[CpuTypeSizeV4],
            .. old.AsSpan(RegistersV3 + RegistersSizeV3),
            .. new byte[StateSizeV3 - old.Length]
        ],
        old.AsSpan(RegistersV3, RegistersSizeV3).ToArray()
    );

    public const string Extension = ".x16snap";

    private const string InfoFile = "snapshot.json";
    private const string StateFile = "cpu_state.bin";
    private const string MemoryFolder = "memory/";

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>
    /// Writes a snapshot. info supplies what the emulator state doesn't know (name, when, the beam position, the ROM
    /// hash); the rest of it is filled in here. extraFiles are added to the zip as they are. The instruction history is
    /// left out unless includeHistory is set.
    /// </summary>
    public static unsafe void Write(Stream stream, SavedState saved, SnapshotFileInfo info, IEnumerable<(string Name, byte[] Data)>? extraFiles = null, bool includeHistory = false)
    {
        var state = saved.State;

        info.Format = Format;
        info.Version = Version;
        info.Frame = state.Frame_Count;
        info.Clock = state.Clock;
        info.Pc = saved.Pc;
        info.CpuStateSize = Unsafe.SizeOf<Emulator.CpuState>();
        info.Buffers = saved.Buffers.Select((b, i) => new SnapshotFileBuffer
        {
            Name = saved.BufferNames[i],
            File = Omit(saved, i, includeHistory) ? null : MemoryFolder + saved.BufferNames[i] + ".bin",
            Size = b.Length
        }).ToList();
        info.Vera = VeraInfo(saved);

        var extras = extraFiles?.ToList() ?? new();
        info.Files = extras.Select(i => i.Name).ToList();

        using var zip = new ZipArchive(stream, ZipArchiveMode.Create, true);

        Add(zip, InfoFile, JsonSerializer.SerializeToUtf8Bytes(info, _jsonOptions));
        Add(zip, StateFile, MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref state, 1)).ToArray());

        for (var i = 0; i < saved.Buffers.Length; i++)
        {
            if (info.Buffers[i].File != null)
                Add(zip, info.Buffers[i].File!, saved.Buffers[i]);
        }

        foreach (var (name, data) in extras)
            Add(zip, name, data);
    }

    /// <summary>
    /// Reads a snapshot written by Write. Throws InvalidDataException if it isn't one, or was written by a version of
    /// the emulator with a different CpuState. Use Emulator.CanRestore to check the memory areas match before restoring.
    /// </summary>
    public static SnapshotFileContents Read(Stream stream)
    {
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read, true);

        var info = JsonSerializer.Deserialize<SnapshotFileInfo>(ReadEntry(zip, InfoFile), _jsonOptions)
            ?? throw new InvalidDataException($"{InfoFile} is empty.");

        if (info.Format != Format)
            throw new InvalidDataException($"This isn't a BitMagic snapshot ('{info.Format}').");

        if (info.Version > Version)
            throw new InvalidDataException($"This snapshot is version {info.Version}, this emulator reads up to version {Version}. It needs a newer BitMagic.");

        var stateBytes = ReadEntry(zip, StateFile);
        var stateSize = Unsafe.SizeOf<Emulator.CpuState>();

        byte[]? registers = null;
        if (info.Version < 4 && stateBytes.Length == StateSize(info.Version) && info.CpuStateSize == stateBytes.Length)
        {
            (stateBytes, registers) = SplitCpu(stateBytes);
            info.CpuStateSize = stateBytes.Length;
        }

        if (stateBytes.Length != stateSize || info.CpuStateSize != stateBytes.Length)
            throw new InvalidDataException("This snapshot was taken with a different version of the emulator, so it can't be restored.");

        var buffers = info.Buffers.Select(i =>
        {
            if (i.File == null)
            {
                if (i.Name != Emulator.HistoryBufferName)
                    throw new InvalidDataException($"The snapshot is missing {i.Name}.");
                return (i.Name, Data: Array.Empty<byte>());
            }

            var data = ReadEntry(zip, i.File);
            if (data.Length != i.Size)
                throw new InvalidDataException($"{i.File} is {data.Length} bytes, {InfoFile} says {i.Size}.");
            return (i.Name, Data: data);
        }).ToList();

        if (registers != null)
            buffers.Insert(0, (Cpu65c02.StateName65c02, registers));

        var saved = new SavedState
        {
            State = MemoryMarshal.Read<Emulator.CpuState>(stateBytes),
            Pc = info.Pc,
            BufferNames = buffers.Select(i => i.Name).ToArray(),
            HistoryOmitted = info.Buffers.Any(i => i.Name == Emulator.HistoryBufferName && i.File == null),
            Buffers = buffers.Select(i => i.Data).ToArray()
        };

        var files = new Dictionary<string, byte[]>();
        foreach (var name in info.Files)
        {
            var entry = zip.GetEntry(name);
            if (entry != null)
                files[name] = ReadEntry(entry);
        }

        return new SnapshotFileContents { State = saved, Info = info, Files = files };
    }

    // a history that wasn't restored isn't there to save either
    private static bool Omit(SavedState saved, int index, bool includeHistory) =>
        saved.BufferNames[index] == Emulator.HistoryBufferName && (!includeHistory || saved.HistoryOmitted);

    // the VERA registers as the CPU sees them, plus the DCSEL=1 values, which aren't visible at the same time as DCSEL=0
    private static SnapshotFileVera VeraInfo(SavedState saved)
    {
        var state = saved.State;
        var ramIndex = Array.IndexOf(saved.BufferNames, "ram");
        var io = ramIndex >= 0 ? saved.Buffers[ramIndex].AsSpan(0x9f20, 0x20).ToArray() : [];

        return new SnapshotFileVera
        {
            Io = Convert.ToHexString(io),
            DcSel = state.DcSel,
            DcHStart = state.Dc_HStart,
            DcHStop = state.Dc_HStop,
            DcVStart = state.Dc_VStart,
            DcVStop = state.Dc_VStop
        };
    }

    private static void Add(ZipArchive zip, string name, byte[] data)
    {
        var entry = zip.CreateEntry(name, CompressionLevel.Optimal);
        using var s = entry.Open();
        s.Write(data);
    }

    private static byte[] ReadEntry(ZipArchive zip, string name) =>
        ReadEntry(zip.GetEntry(name) ?? throw new InvalidDataException($"The snapshot is missing {name}."));

    private static byte[] ReadEntry(ZipArchiveEntry entry)
    {
        using var s = entry.Open();
        using var ms = new MemoryStream();
        s.CopyTo(ms);
        return ms.ToArray();
    }
}

/// <summary>
/// snapshot.json in a snapshot file.
/// </summary>
public class SnapshotFileInfo
{
    public string Format { get; set; } = "";
    public int Version { get; set; }
    public string Name { get; set; } = "";
    public DateTime Created { get; set; }
    public uint Frame { get; set; }
    public ulong Clock { get; set; }
    public ushort Pc { get; set; }
    public int BeamX { get; set; }
    public int BeamY { get; set; }

    /// <summary>
    /// SHA-256 of the ROM it was taken with, see Emulator.RomHash.
    /// </summary>
    public string? RomSha256 { get; set; }

    public int CpuStateSize { get; set; }
    public List<SnapshotFileBuffer> Buffers { get; set; } = new();
    public SnapshotFileVera Vera { get; set; } = new();

    /// <summary>
    /// The extra files in the zip.
    /// </summary>
    public List<string> Files { get; set; } = new();
}

public class SnapshotFileBuffer
{
    public string Name { get; set; } = "";
    /// <summary>
    /// The file in the zip, or null if it wasn't saved (only the instruction history can be left out).
    /// </summary>
    public string? File { get; set; }
    public int Size { get; set; }
}

public class SnapshotFileVera
{
    /// <summary>
    /// $9F20-$9F3F as the CPU would read them, as hex. $9F29-$9F2C depend on DcSel.
    /// </summary>
    public string Io { get; set; } = "";

    public byte DcSel { get; set; }

    // DCSEL=1, in pixels and lines rather than the register values (HSTART/HSTOP are /4, VSTART/VSTOP /2)
    public ushort DcHStart { get; set; }
    public ushort DcHStop { get; set; }
    public ushort DcVStart { get; set; }
    public ushort DcVStop { get; set; }
}

public class SnapshotFileContents
{
    public SavedState State { get; init; } = null!;
    public SnapshotFileInfo Info { get; init; } = null!;
    public Dictionary<string, byte[]> Files { get; init; } = new();
}
