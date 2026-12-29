using BitMagic.X16Emulator.Snapshot;

namespace BitMagic.X16Emulator.Tests.Opcodes65816;

/// <summary>
/// What the 65816's registers are when the test's code starts: emulation mode, or native with these sizes for A and the index
/// registers.
/// </summary>
public enum Mode
{
    Emulation,
    A8X8,
    A8X16,
    A16X8,
    A16X16
}

internal static class Code816
{
    /// <summary>Where the code is.</summary>
    public const int Start = 0x810;

    public static bool A16(this Mode mode) => mode is Mode.A16X8 or Mode.A16X16;
    public static bool X16(this Mode mode) => mode is Mode.A8X16 or Mode.A16X16;

    /// <summary>
    /// Runs some code to its stp, starting with these sizes. The code's built for them too. Everything else is 0, apart from
    /// the stack pointer which is $01F0.
    /// </summary>
    /// <param name="opcode">What the first instruction should be, so a test knows it's running the one it's for.</param>
    public static async Task<X16TestRun> Run(Mode mode, string code, Action<Cpu65816>? registers = null, Action<Emulator>? setup = null, int? opcode = null,
        Emulator.EmulatorResult expect = Emulator.EmulatorResult.DebugOpCode)
    {
        var run = await X16Test.Code($@"
                .machine CommanderX16
                .cpu WDC65c816
                .org ${Start:x}
                {(mode.A16() ? ".a16" : ".a8")}
                {(mode.X16() ? ".i16" : ".i8")}
                {code}
                stp")
            .Setup(emulator =>
            {
                var cpu = (Cpu65816)emulator.Cpu;
                (cpu.Emulation, cpu.Memory8Bit, cpu.Index8Bit) = (mode == Mode.Emulation, !mode.A16(), !mode.X16());
                cpu.StackPointer = 0x1f0;

                registers?.Invoke(cpu);
                setup?.Invoke(emulator);
            })
            .Expect(expect)
            .Run();

        if (opcode != null)
            Assert.AreEqual($"{opcode:X2}", $"{run.Emulator.Memory[Start]:X2}", $"'{code}' isn't the opcode the test is for.");

        return run;
    }

    /// <summary>
    /// An instruction with A and an immediate, to check its result and flags. A is always all 16 bits of it.
    /// </summary>
    public static async Task Immediate(string name, Mode mode, string flags, int a, int operand, int result, string resultFlags)
    {
        using var run = await Run(mode, $"{name} #${operand.ToString(mode.A16() ? "x4" : "x2")}", cpu =>
        {
            cpu.A = (uint)a;
            cpu.SetFlags(flags);
        });

        run.Compare()
            .Is(Registers.A, result)
            .Flags(resultFlags)
            .StoppedAt(Start + (mode.A16() ? 4 : 3), mode.A16() ? 3 : 2)
            .AssertNoOtherChangesExceptIo();
    }

    /// <summary>An instruction that changes A.</summary>
    public static async Task Accumulator(string name, int opcode, Mode mode, string flags, int a, int result, string resultFlags)
    {
        using var run = await Run(mode, name, cpu =>
        {
            cpu.A = (uint)a;
            cpu.SetFlags(flags);
        }, opcode: opcode);

        run.Compare()
            .Is(Registers.A, result)
            .Flags(resultFlags)
            .StoppedAt(Start + 2, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    /// <summary>As CpuFlags, from letters: "NC" is Negative and Carry.</summary>
    public static CpuFlags[] Flags(string flags) => flags.Select(i => i switch
    {
        'N' => CpuFlags.Negative,
        'V' => CpuFlags.Overflow,
        'M' => CpuFlags.Memory8Bit,
        'X' => CpuFlags.Index8Bit,
        'D' => CpuFlags.Decimal,
        'I' => CpuFlags.InterruptDisable,
        'Z' => CpuFlags.Zero,
        'C' => CpuFlags.Carry,
        _ => throw new ArgumentException($"There's no flag '{i}'.")
    }).ToArray();

    /// <summary>Checks all the flags but the register sizes, from letters. "" is none set.</summary>
    public static SnapshotResultTest Flags(this SnapshotResultTest compare, string flags) => compare.Flags(Flags(flags));

    public static void SetFlags(this Cpu65816 cpu, string flags)
    {
        foreach (var flag in Flags(flags))
            cpu.Flag(flag).Set(true);
    }

    /// <summary>Checks a 16 bit value in memory, low byte first.</summary>
    public static SnapshotResultTest IsWord(this SnapshotResultTest compare, int address, int value) =>
        compare.Is(MemoryAreas.Ram, address, [(byte)value, (byte)(value >> 8)]);

    /// <summary>Where the CPU goes for an interrupt, eg the native IRQ's is $FFEE.</summary>
    public static void SetVector(this Emulator emulator, int vector, int address) =>
        (emulator.RomBank[vector & 0x3fff], emulator.RomBank[(vector & 0x3fff) + 1]) = ((byte)address, (byte)(address >> 8));

    public static void Write(this Emulator emulator, int address, params int[] values)
    {
        foreach (var value in values)
            emulator.Memory[address++] = (byte)value;
    }
}
