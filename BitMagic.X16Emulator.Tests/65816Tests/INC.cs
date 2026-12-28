namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class INC
{
    private static readonly MemoryInstruction _instruction = new("inc", MemoryUse.Modify)
    {
        Setup = cpu =>
        {
            cpu.SetFlags("C");
        },
        Memory = 0x80ff,
        With8Bits = new() { Memory = 0x8000, Flags = "ZC" },
        With16Bits = new() { Memory = 0x8100, Flags = "NC" }
    };

    [TestMethod]
    [DataRow(0xe6, "$12", 5)]
    [DataRow(0xf6, "$12,x", 6)]
    [DataRow(0xee, "$3480", 6)]
    [DataRow(0xfe, "$3480,x", 7)]
    public Task AddressModes(int opcode, string mode, int cycles) => _instruction.Test(opcode, mode, cycles);

    [TestMethod]
    [DataRow(0x1a, Mode.Emulation, "", 0x12ff, 0x1200, "Z")]
    [DataRow(0x1a, Mode.A8X8, "", 0x12ff, 0x1200, "Z")]
    [DataRow(0x1a, Mode.A8X8, "C", 0x127f, 0x1280, "NC")]
    [DataRow(0x1a, Mode.A16X16, "", 0x00ff, 0x0100, "")]
    [DataRow(0x1a, Mode.A16X16, "", 0x7fff, 0x8000, "N")]
    [DataRow(0x1a, Mode.A16X16, "", 0xffff, 0x0000, "Z")]
    public Task Accumulator(int opcode, Mode mode, string flags, int a, int result, string resultFlags) =>
        Code816.Accumulator("inc", opcode, mode, flags, a, result, resultFlags);
}
