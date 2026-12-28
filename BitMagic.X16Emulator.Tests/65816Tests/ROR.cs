namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class ROR
{
    private static readonly MemoryInstruction _instruction = new("ror", MemoryUse.Modify)
    {
        Setup = cpu =>
        {
            cpu.SetFlags("C");
        },
        Memory = 0x8765,
        With8Bits = new() { Memory = 0x87b2, Flags = "NC" },
        With16Bits = new() { Memory = 0xc3b2, Flags = "NC" }
    };

    [TestMethod]
    [DataRow(0x66, "$12", 5)]
    [DataRow(0x76, "$12,x", 6)]
    [DataRow(0x6e, "$3480", 6)]
    [DataRow(0x7e, "$3480,x", 7)]
    public Task AddressModes(int opcode, string mode, int cycles) => _instruction.Test(opcode, mode, cycles);

    [TestMethod]
    [DataRow(0x6a, Mode.Emulation, "C", 0x1201, 0x1280, "NC")]
    [DataRow(0x6a, Mode.A8X8, "C", 0x1201, 0x1280, "NC")]
    [DataRow(0x6a, Mode.A8X8, "", 0x1201, 0x1200, "ZC")]
    [DataRow(0x6a, Mode.A16X16, "C", 0x0001, 0x8000, "NC")]
    [DataRow(0x6a, Mode.A16X16, "", 0x0100, 0x0080, "")]
    [DataRow(0x6a, Mode.A16X16, "", 0x0001, 0x0000, "ZC")]
    public Task Accumulator(int opcode, Mode mode, string flags, int a, int result, string resultFlags) =>
        Code816.Accumulator("ror", opcode, mode, flags, a, result, resultFlags);
}
