namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class ROL
{
    private static readonly MemoryInstruction _instruction = new("rol", MemoryUse.Modify)
    {
        Setup = cpu =>
        {
            cpu.SetFlags("C");
        },
        Memory = 0x8765,
        With8Bits = new() { Memory = 0x87cb, Flags = "N" },
        With16Bits = new() { Memory = 0x0ecb, Flags = "C" }
    };

    [TestMethod]
    [DataRow(0x26, "$12", 5)]
    [DataRow(0x36, "$12,x", 6)]
    [DataRow(0x2e, "$3480", 6)]
    [DataRow(0x3e, "$3480,x", 7)]
    public Task AddressModes(int opcode, string mode, int cycles) => _instruction.Test(opcode, mode, cycles);

    [TestMethod]
    [DataRow(0x2a, Mode.Emulation, "C", 0x1280, 0x1201, "C")]
    [DataRow(0x2a, Mode.A8X8, "C", 0x1280, 0x1201, "C")]
    [DataRow(0x2a, Mode.A8X8, "", 0x1280, 0x1200, "ZC")]
    [DataRow(0x2a, Mode.A16X16, "C", 0x0080, 0x0101, "")]
    [DataRow(0x2a, Mode.A16X16, "", 0x4000, 0x8000, "N")]
    [DataRow(0x2a, Mode.A16X16, "", 0x8000, 0x0000, "ZC")]
    public Task Accumulator(int opcode, Mode mode, string flags, int a, int result, string resultFlags) =>
        Code816.Accumulator("rol", opcode, mode, flags, a, result, resultFlags);
}
