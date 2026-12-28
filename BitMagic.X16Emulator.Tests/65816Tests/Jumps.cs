using BitMagic.X16Emulator.Snapshot;

namespace BitMagic.X16Emulator.Tests.Opcodes65816;

// Jumps, calls and returns. They all end up at $4000, where there's a stp.
[TestClass]
public class Jumps
{
    private const int There = 0x4000;
    private const int Pointer = 0x30ff; // over a page, which the NMOS 6502 got wrong

    private static Task<X16TestRun> Run(Mode mode, string code, int opcode, Action<Cpu65816>? registers = null, Action<Emulator>? setup = null) =>
        Code816.Run(mode, code, registers, e =>
        {
            e.Write(There, 0xdb);
            setup?.Invoke(e);
        }, opcode);

    [TestMethod]
    [DataRow(0x4c, "jmp $4000", Mode.Emulation, 0, 3)]
    [DataRow(0x4c, "jmp $4000", Mode.A16X16, 0, 3)]
    [DataRow(0x6c, "jmp ($30ff)", Mode.Emulation, 0, 5)] // one less than a 65C02
    [DataRow(0x6c, "jmp ($30ff)", Mode.A16X16, 0, 5)]
    [DataRow(0x7c, "jmp ($30f0,x)", Mode.Emulation, 0x0f, 6)]
    [DataRow(0x7c, "jmp ($3000,x)", Mode.A16X8, 0xff, 6)]
    [DataRow(0x7c, "jmp ($1000,x)", Mode.A8X16, 0x20ff, 6)]
    public async Task Jmp(int opcode, string code, Mode mode, int x, int cycles)
    {
        using var run = await Run(mode, code, opcode, cpu => cpu.X = (uint)x, e => e.Write(Pointer, 0x00, 0x40));

        run.Compare()
            .Flags("")
            .StoppedAt(There + 1, cycles)
            .AssertNoOtherChangesExceptIo();
    }

    // the bank is kept, though it doesn't change where it goes
    [TestMethod]
    [DataRow(0x5c, "jml $124000", Mode.Emulation, 4)]
    [DataRow(0x5c, "jml $124000", Mode.A16X16, 4)]
    [DataRow(0xdc, "jml [$30ff]", Mode.Emulation, 6)]
    [DataRow(0xdc, "jml [$30ff]", Mode.A16X16, 6)]
    public async Task Jml(int opcode, string code, Mode mode, int cycles)
    {
        using var run = await Run(mode, code, opcode, setup: e => e.Write(Pointer, 0x00, 0x40, 0x12));

        run.Compare()
            .Is(Registers.Pbr, 0x12)
            .Flags("")
            .StoppedAt(There + 1, cycles)
            .AssertNoOtherChangesExceptIo();
    }

    // what's on the stack is the address of the instruction's last byte
    [TestMethod]
    [DataRow(0x20, "jsr $4000", Mode.Emulation, 0x01f0, 0, 6)]
    [DataRow(0x20, "jsr $4000", Mode.A16X16, 0x5000, 0, 6)]
    [DataRow(0xfc, "jsr ($30f0,x)", Mode.Emulation, 0x01f0, 0x0f, 8)]
    [DataRow(0xfc, "jsr ($1000,x)", Mode.A8X16, 0x5000, 0x20ff, 8)]
    public async Task Jsr(int opcode, string code, Mode mode, int sp, int x, int cycles)
    {
        using var run = await Run(mode, code, opcode, cpu => (cpu.StackPointer, cpu.X) = ((uint)sp, (uint)x), e => e.Write(Pointer, 0x00, 0x40));

        run.Compare()
            .Is(Registers.Sp, sp - 2)
            .IsWord(sp - 1, 0x0812)
            .Flags("")
            .StoppedAt(There + 1, cycles)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    [DataRow(0x22, Mode.Emulation, 0x01f0)]
    [DataRow(0x22, Mode.A16X16, 0x5000)]
    public async Task Jsl(int opcode, Mode mode, int sp)
    {
        using var run = await Run(mode, "jsl $124000", opcode, cpu => (cpu.StackPointer, cpu.Pbr) = ((uint)sp, 0x34));

        run.Compare()
            .Is(Registers.Sp, sp - 3)
            .Is(Registers.Pbr, 0x12)
            .Is(MemoryAreas.Ram, sp - 2, [0x13, 0x08, 0x34])
            .Flags("")
            .StoppedAt(There + 1, cycles: 8)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    [DataRow(0x60, Mode.Emulation, 0x01f0)]
    [DataRow(0x60, Mode.A16X16, 0x5000)]
    public async Task Rts(int opcode, Mode mode, int sp)
    {
        using var run = await Run(mode, "rts", opcode, cpu => (cpu.StackPointer, cpu.Pbr) = ((uint)sp, 0x34), e => e.Write(sp + 1, 0xff, 0x3f));

        run.Compare()
            .Is(Registers.Sp, sp + 2)
            .Flags("")
            .StoppedAt(There + 1, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    [DataRow(0x6b, Mode.Emulation, 0x01f0)]
    [DataRow(0x6b, Mode.A16X16, 0x5000)]
    public async Task Rtl(int opcode, Mode mode, int sp)
    {
        using var run = await Run(mode, "rtl", opcode, cpu => (cpu.StackPointer, cpu.Pbr) = ((uint)sp, 0x34), e => e.Write(sp + 1, 0xff, 0x3f, 0x12));

        run.Compare()
            .Is(Registers.Sp, sp + 3)
            .Is(Registers.Pbr, 0x12)
            .Flags("")
            .StoppedAt(There + 1, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    // there and back
    [TestMethod]
    [DataRow("jsr sub", "rts", Mode.Emulation, 12)]
    [DataRow("jsr sub", "rts", Mode.A16X16, 12)]
    [DataRow("jsl sub", "rtl", Mode.Emulation, 14)]
    [DataRow("jsl sub", "rtl", Mode.A16X16, 14)]
    public async Task CallAndReturn(string call, string ret, Mode mode, int cycles)
    {
        using var run = await Code816.Run(mode, $"{call}\nbra done\n.sub:\n{ret}\n.done:");

        run.Compare()
            .IgnoreStackHistory()
            .Flags("")
            .StoppedAt(call == "jsr sub" ? 0x817 : 0x818, cycles + 3)
            .AssertNoOtherChangesExceptIo();
    }

    // in emulation mode there's no bank on the stack, and the sizes can't change
    [TestMethod]
    [DataRow(0x40)]
    public async Task Rti_Emulation(int opcode)
    {
        using var run = await Run(Mode.Emulation, "rti", opcode, cpu => cpu.Pbr = 0x34, e => e.Write(0x1f1, 0x81, 0x00, 0x40));

        run.Compare()
            .Is(Registers.Sp, 0x1f3)
            .Flags("NCMX")
            .StoppedAt(There + 1, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    [DataRow(0x40, 0x81, "NC", Mode.A16X16)]
    [DataRow(0x40, 0xa1, "NC", Mode.A8X16)]
    [DataRow(0x40, 0x70, "V", Mode.A8X8)]
    public async Task Rti_Native(int opcode, int status, string flags, Mode after)
    {
        using var run = await Run(Mode.A16X16, "rti", opcode, cpu => (cpu.StackPointer, cpu.X) = (0x5000, 0x1234), e => e.Write(0x5001, status, 0x00, 0x40, 0x12));

        run.Compare()
            .Is(Registers.Sp, 0x5004)
            .Is(Registers.Pbr, 0x12)
            .Is(Registers.X, after.X16() ? 0x1234 : 0x34)
            .Is(CpuFlags.Memory8Bit, !after.A16())
            .Is(CpuFlags.Index8Bit, !after.X16())
            .Flags(flags)
            .StoppedAt(There + 1, cycles: 7)
            .AssertNoOtherChangesExceptIo();
    }
}
