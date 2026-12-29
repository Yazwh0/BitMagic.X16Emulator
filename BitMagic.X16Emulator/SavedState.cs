using static BitMagic.X16Emulator.Emulator;

namespace BitMagic.X16Emulator;

/// <summary>
/// A copy of the machine taken by Emulator.SaveState, put back with Emulator.RestoreState. SavedStateFile writes one to
/// a file and reads it back; Emulator.CanRestore says whether it'll fit another emulator. Doesn't include the ROM, the
/// SD card, the YM2151, the modem or anything the debugger owns, such as breakpoints.
/// </summary>
public class SavedState
{
    internal CpuState State { get; init; }

    // each native buffer as raw bytes, in the order Emulator.SavedBuffers lists them, and their names
    internal byte[][] Buffers { get; init; } = [];
    internal string[] BufferNames { get; init; } = [];

    /// <summary>
    /// The instruction history wasn't saved with it, so restoring it leaves the history empty.
    /// </summary>
    public bool HistoryOmitted { get; init; }

    public ulong Clock => State.Clock;
    public uint Frame => State.Frame_Count;
    public ushort Pc { get; init; }

    /// <summary>The CPU it's from, as EmulatorOptions.Cpu. It can only be restored to an emulator with the same one.</summary>
    public string? CpuName => EmulatorCpu.NameFromState(BufferNames);

    public long Size => Buffers.Sum(i => (long)i.Length);
}
