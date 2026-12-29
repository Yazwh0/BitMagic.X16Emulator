using BitMagic.X16Emulator.Snapshot;

namespace BitMagic.X16Emulator.Tests.Opcodes65816;

// The stack is in page 1 in emulation mode, and it's put in $5000 for native mode as it can be anywhere.
[TestClass]
public class Stack
{
    private static int Sp(Mode mode) => mode == Mode.Emulation ? 0x01f0 : 0x5000;

    [TestMethod]
    [DataRow(0x48, "pha", Mode.Emulation, 0x12, 1, 3)]
    [DataRow(0x48, "pha", Mode.A8X16, 0x12, 1, 3)]
    [DataRow(0x48, "pha", Mode.A16X8, 0x9a12, 2, 4)]
    [DataRow(0xda, "phx", Mode.Emulation, 0x34, 1, 3)]
    [DataRow(0xda, "phx", Mode.A16X8, 0x34, 1, 3)]
    [DataRow(0xda, "phx", Mode.A8X16, 0x5634, 2, 4)]
    [DataRow(0x5a, "phy", Mode.Emulation, 0x56, 1, 3)]
    [DataRow(0x5a, "phy", Mode.A16X8, 0x56, 1, 3)]
    [DataRow(0x5a, "phy", Mode.A8X16, 0x7856, 2, 4)]
    // the other two bits are always set in emulation mode, and the register sizes in native
    [DataRow(0x08, "php", Mode.Emulation, 0xb1, 1, 3)]
    [DataRow(0x08, "php", Mode.A8X8, 0xb1, 1, 3)]
    [DataRow(0x08, "php", Mode.A16X8, 0x91, 1, 3)]
    [DataRow(0x08, "php", Mode.A8X16, 0xa1, 1, 3)]
    [DataRow(0x08, "php", Mode.A16X16, 0x81, 1, 3)]
    // these are their own size, whatever A and X are
    [DataRow(0x8b, "phb", Mode.Emulation, 0x21, 1, 3)]
    [DataRow(0x8b, "phb", Mode.A16X16, 0x21, 1, 3)]
    [DataRow(0x4b, "phk", Mode.Emulation, 0x43, 1, 3)]
    [DataRow(0x4b, "phk", Mode.A16X16, 0x43, 1, 3)]
    [DataRow(0x0b, "phd", Mode.Emulation, 0x2034, 2, 4)]
    [DataRow(0x0b, "phd", Mode.A8X8, 0x2034, 2, 4)]
    [DataRow(0x0b, "phd", Mode.A16X16, 0x2034, 2, 4)]
    [DataRow(0xf4, "pea $1234", Mode.Emulation, 0x1234, 2, 5)]
    [DataRow(0xf4, "pea $1234", Mode.A8X8, 0x1234, 2, 5)]
    [DataRow(0xd4, "pei ($12)", Mode.Emulation, 0x9876, 2, 7)] // 6, and one as D isn't on a page
    [DataRow(0xd4, "pei ($12)", Mode.A8X8, 0x9876, 2, 7)]
    [DataRow(0x62, "per $4000", Mode.Emulation, 0x4000, 2, 6)]
    [DataRow(0x62, "per $0123", Mode.A8X8, 0x0123, 2, 6)]
    public async Task Push(int opcode, string code, Mode mode, int value, int size, int cycles)
    {
        using var run = await Code816.Run(mode, code, cpu =>
        {
            (cpu.A, cpu.D, cpu.Dbr, cpu.Pbr) = (0x9a12, 0x2034, 0x21, 0x43);
            (cpu.X, cpu.Y) = mode.X16() ? (0x5634u, 0x7856u) : (0x34, 0x56);
            cpu.StackPointer = (uint)Sp(mode);
            cpu.SetFlags("NC");
        }, e => e.Write(0x2046, 0x76, 0x98), opcode);

        var compare = run.Compare()
            .Is(Registers.Sp, Sp(mode) - size)
            .Flags("NC")
            .StoppedAt(0x811 + Length(code), cycles);

        if (size == 2)
            compare.IsWord(Sp(mode) - 1, value);
        else
            compare.Is(MemoryAreas.Ram, Sp(mode), value);

        compare.AssertNoOtherChangesExceptIo();
    }

    private static int Length(string code) => code[..3] switch { "pea" or "per" => 3, "pei" => 2, _ => 1 };

    [TestMethod]
    // the stack has $80, $12
    [DataRow(0x68, "pla", Mode.Emulation, Registers.A, 0x5680, 1, 4, "N")]
    [DataRow(0x68, "pla", Mode.A8X16, Registers.A, 0x5680, 1, 4, "N")]
    [DataRow(0x68, "pla", Mode.A16X8, Registers.A, 0x1280, 2, 5, "")]
    [DataRow(0xfa, "plx", Mode.Emulation, Registers.X, 0x80, 1, 4, "N")]
    [DataRow(0xfa, "plx", Mode.A16X8, Registers.X, 0x80, 1, 4, "N")]
    [DataRow(0xfa, "plx", Mode.A8X16, Registers.X, 0x1280, 2, 5, "")]
    [DataRow(0x7a, "ply", Mode.Emulation, Registers.Y, 0x80, 1, 4, "N")]
    [DataRow(0x7a, "ply", Mode.A16X8, Registers.Y, 0x80, 1, 4, "N")]
    [DataRow(0x7a, "ply", Mode.A8X16, Registers.Y, 0x1280, 2, 5, "")]
    [DataRow(0xab, "plb", Mode.Emulation, Registers.Dbr, 0x80, 1, 4, "N")]
    [DataRow(0xab, "plb", Mode.A16X16, Registers.Dbr, 0x80, 1, 4, "N")]
    [DataRow(0x2b, "pld", Mode.Emulation, Registers.D, 0x1280, 2, 5, "")]
    [DataRow(0x2b, "pld", Mode.A8X8, Registers.D, 0x1280, 2, 5, "")]
    public async Task Pull(int opcode, string code, Mode mode, Registers register, int value, int size, int cycles, string flags)
    {
        using var run = await Code816.Run(mode, code, cpu =>
        {
            cpu.A = 0x5678;
            cpu.StackPointer = (uint)Sp(mode);
        }, e => e.Write(Sp(mode) + 1, 0x80, 0x12), opcode);

        run.Compare()
            .Is(register, value)
            .Is(Registers.Sp, Sp(mode) + size)
            .Flags(flags)
            .StoppedAt(0x812, cycles)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    [DataRow(0x28, Mode.Emulation, 0xc3, "NVZC", Mode.Emulation)]
    [DataRow(0x28, Mode.A16X16, 0xc3, "NVZC", Mode.A16X16)]
    [DataRow(0x28, Mode.A16X16, 0x3c, "DI", Mode.A8X8)]
    [DataRow(0x28, Mode.A16X16, 0x20, "", Mode.A8X16)]
    [DataRow(0x28, Mode.A8X8, 0x10, "", Mode.A16X8)]
    public async Task Plp(int opcode, Mode mode, int status, string flags, Mode after)
    {
        var x = mode.X16() ? 0x1234 : 0x34;

        using var run = await Code816.Run(mode, "plp", cpu => (cpu.StackPointer, cpu.X) = ((uint)Sp(mode), (uint)x), e => e.Write(Sp(mode) + 1, status), opcode);

        run.Compare()
            .Is(Registers.Sp, Sp(mode) + 1)
            .Is(Registers.X, after.X16() ? x : 0x34)
            .Is(CpuFlags.Memory8Bit, !after.A16())
            .Is(CpuFlags.Index8Bit, !after.X16())
            .Flags(flags)
            .StoppedAt(0x812, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    // the 65C02's instructions go round page 1 in emulation mode
    [TestMethod]
    public async Task Emulation_Wraps()
    {
        using var run = await Code816.Run(Mode.Emulation, @"
                lda #$12
                pha
                lda #$34
                pha", cpu => cpu.StackPointer = 0x100);

        run.Compare()
            .Is(Registers.A, 0x34)
            .Is(Registers.Sp, 0x1fe)
            .Is(MemoryAreas.Ram, 0x100, 0x12)
            .Is(MemoryAreas.Ram, 0x1ff, 0x34)
            .Flags("")
            .StoppedAt(0x817, cycles: 10)
            .AssertNoOtherChangesExceptIo();
    }

    // but the 65816's own don't until they've finished
    [TestMethod]
    public async Task Emulation_NewInstructionsDontWrap()
    {
        using var run = await Code816.Run(Mode.Emulation, "pea $1234", cpu => cpu.StackPointer = 0x100);

        run.Compare()
            .Is(Registers.Sp, 0x1fe)
            .IsWord(0x0ff, 0x1234)
            .Flags("")
            .StoppedAt(0x814, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }
}
