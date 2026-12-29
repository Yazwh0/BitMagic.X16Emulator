namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class ASL
{
    private static readonly MemoryInstruction _instruction = new("asl", MemoryUse.Modify)
    {
        Setup = cpu =>
        {
            cpu.SetFlags("C");
        },
        Memory = 0x8765,
        With8Bits = new() { Memory = 0x87ca, Flags = "N" },
        With16Bits = new() { Memory = 0x0eca, Flags = "C" }
    };

    [TestMethod]
    [DataRow(0x06, "$12", 5)]
    [DataRow(0x16, "$12,x", 6)]
    [DataRow(0x0e, "$3480", 6)]
    [DataRow(0x1e, "$3480,x", 7)]
    public Task AddressModes(int opcode, string mode, int cycles) => _instruction.Test(opcode, mode, cycles);

    [TestMethod]
    [DataRow(0x0a, Mode.Emulation, "", 0x1281, 0x1202, "C")]
    [DataRow(0x0a, Mode.A8X8, "", 0x1281, 0x1202, "C")]
    [DataRow(0x0a, Mode.A8X8, "", 0x1240, 0x1280, "N")]
    [DataRow(0x0a, Mode.A8X8, "", 0x1280, 0x1200, "ZC")]
    [DataRow(0x0a, Mode.A16X16, "", 0x0080, 0x0100, "")]
    [DataRow(0x0a, Mode.A16X16, "", 0x4000, 0x8000, "N")]
    [DataRow(0x0a, Mode.A16X16, "", 0x8000, 0x0000, "ZC")]
    public Task Accumulator(int opcode, Mode mode, string flags, int a, int result, string resultFlags) =>
        Code816.Accumulator("asl", opcode, mode, flags, a, result, resultFlags);
}
