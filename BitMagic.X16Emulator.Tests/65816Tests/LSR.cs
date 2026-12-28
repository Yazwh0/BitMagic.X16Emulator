namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class LSR
{
    private static readonly MemoryInstruction _instruction = new("lsr", MemoryUse.Modify)
    {
        Setup = cpu =>
        {
            cpu.SetFlags("C");
        },
        Memory = 0x8701,
        With8Bits = new() { Memory = 0x8700, Flags = "ZC" },
        With16Bits = new() { Memory = 0x4380, Flags = "C" }
    };

    [TestMethod]
    [DataRow(0x46, "$12", 5)]
    [DataRow(0x56, "$12,x", 6)]
    [DataRow(0x4e, "$3480", 6)]
    [DataRow(0x5e, "$3480,x", 7)]
    public Task AddressModes(int opcode, string mode, int cycles) => _instruction.Test(opcode, mode, cycles);

    [TestMethod]
    [DataRow(0x4a, Mode.Emulation, "", 0x1201, 0x1200, "ZC")]
    [DataRow(0x4a, Mode.A8X8, "", 0x1201, 0x1200, "ZC")]
    [DataRow(0x4a, Mode.A8X8, "C", 0x1280, 0x1240, "")]
    [DataRow(0x4a, Mode.A16X16, "", 0x0100, 0x0080, "")]
    [DataRow(0x4a, Mode.A16X16, "", 0x0001, 0x0000, "ZC")]
    [DataRow(0x4a, Mode.A16X16, "N", 0x8000, 0x4000, "")]
    public Task Accumulator(int opcode, Mode mode, string flags, int a, int result, string resultFlags) =>
        Code816.Accumulator("lsr", opcode, mode, flags, a, result, resultFlags);
}
