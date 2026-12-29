namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class DEC
{
    private static readonly MemoryInstruction _instruction = new("dec", MemoryUse.Modify)
    {
        Setup = cpu =>
        {
            cpu.SetFlags("C");
        },
        Memory = 0x8000,
        With8Bits = new() { Memory = 0x80ff, Flags = "NC" },
        With16Bits = new() { Memory = 0x7fff, Flags = "C" }
    };

    [TestMethod]
    [DataRow(0xc6, "$12", 5)]
    [DataRow(0xd6, "$12,x", 6)]
    [DataRow(0xce, "$3480", 6)]
    [DataRow(0xde, "$3480,x", 7)]
    public Task AddressModes(int opcode, string mode, int cycles) => _instruction.Test(opcode, mode, cycles);

    [TestMethod]
    [DataRow(0x3a, Mode.Emulation, "", 0x1200, 0x12ff, "N")]
    [DataRow(0x3a, Mode.A8X8, "", 0x1200, 0x12ff, "N")]
    [DataRow(0x3a, Mode.A8X8, "C", 0x1201, 0x1200, "ZC")]
    [DataRow(0x3a, Mode.A16X16, "", 0x0100, 0x00ff, "")]
    [DataRow(0x3a, Mode.A16X16, "", 0x0000, 0xffff, "N")]
    [DataRow(0x3a, Mode.A16X16, "", 0x0001, 0x0000, "Z")]
    public Task Accumulator(int opcode, Mode mode, string flags, int a, int result, string resultFlags) =>
        Code816.Accumulator("dec", opcode, mode, flags, a, result, resultFlags);
}
