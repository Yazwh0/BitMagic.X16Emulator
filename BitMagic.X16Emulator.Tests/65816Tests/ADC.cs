namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class ADC
{
    private static readonly MemoryInstruction _instruction = new("adc", MemoryUse.Read)
    {
        Setup = cpu =>
        {
            cpu.A = 0x1a21;
            cpu.SetFlags("C");
        },
        Memory = 0x8765,
        With8Bits = new() { A = 0x1a87, Flags = "NV" },
        With16Bits = new() { A = 0xa187, Flags = "N" }
    };

    [TestMethod]
    [DataRow(0x69, "#", 2)]
    [DataRow(0x65, "$12", 3)]
    [DataRow(0x75, "$12,x", 4)]
    [DataRow(0x72, "($12)", 5)]
    [DataRow(0x67, "[$12]", 6)]
    [DataRow(0x61, "($12,x)", 6)]
    [DataRow(0x71, "($12),y", 5)]
    [DataRow(0x77, "[$12],y", 6)]
    [DataRow(0x6d, "$3480", 4)]
    [DataRow(0x7d, "$3480,x", 4)]
    [DataRow(0x79, "$3480,y", 4)]
    [DataRow(0x6f, "$013480", 5)]
    [DataRow(0x7f, "$013480,x", 5)]
    [DataRow(0x63, "$05,s", 4)]
    [DataRow(0x73, "($05,s),y", 7)]
    public Task AddressModes(int opcode, string mode, int cycles) => _instruction.Test(opcode, mode, cycles);

    [TestMethod]
    [DataRow(Mode.Emulation, "", 0x12ff, 0x01, 0x1200, "ZC")]
    [DataRow(Mode.A8X8, "", 0x12ff, 0x01, 0x1200, "ZC")]
    [DataRow(Mode.A8X8, "", 0x127f, 0x01, 0x1280, "NV")]
    [DataRow(Mode.A8X8, "", 0x1280, 0x80, 0x1200, "VZC")]
    [DataRow(Mode.A8X8, "C", 0x1200, 0x00, 0x1201, "")]
    [DataRow(Mode.A16X16, "", 0xffff, 0x0001, 0x0000, "ZC")]
    [DataRow(Mode.A16X16, "", 0x7fff, 0x0001, 0x8000, "NV")]
    [DataRow(Mode.A16X16, "", 0x8000, 0x8000, 0x0000, "VZC")]
    [DataRow(Mode.A16X16, "", 0x00ff, 0x0001, 0x0100, "")]
    [DataRow(Mode.A16X16, "C", 0x00ff, 0x0000, 0x0100, "")]
    [DataRow(Mode.Emulation, "D", 0x1299, 0x01, 0x1200, "DZC")]
    [DataRow(Mode.A8X8, "D", 0x1299, 0x01, 0x1200, "DZC")]
    [DataRow(Mode.A8X8, "DC", 0x1258, 0x46, 0x1205, "VDC")]
    [DataRow(Mode.A16X16, "D", 0x1999, 0x0001, 0x2000, "D")]
    [DataRow(Mode.A16X16, "D", 0x1234, 0x8766, 0x0000, "DZC")]
    public Task Values(Mode mode, string flags, int a, int operand, int result, string resultFlags) =>
        Code816.Immediate("adc", mode, flags, a, operand, result, resultFlags);
}
