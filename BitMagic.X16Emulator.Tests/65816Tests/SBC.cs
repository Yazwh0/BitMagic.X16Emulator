namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class SBC
{
    private static readonly MemoryInstruction _instruction = new("sbc", MemoryUse.Read)
    {
        Setup = cpu =>
        {
            cpu.A = 0x1a21;
            cpu.SetFlags("C");
        },
        Memory = 0x8765,
        With8Bits = new() { A = 0x1abc, Flags = "N" },
        With16Bits = new() { A = 0x92bc, Flags = "NV" }
    };

    [TestMethod]
    [DataRow(0xe9, "#", 2)]
    [DataRow(0xe5, "$12", 3)]
    [DataRow(0xf5, "$12,x", 4)]
    [DataRow(0xf2, "($12)", 5)]
    [DataRow(0xe7, "[$12]", 6)]
    [DataRow(0xe1, "($12,x)", 6)]
    [DataRow(0xf1, "($12),y", 5)]
    [DataRow(0xf7, "[$12],y", 6)]
    [DataRow(0xed, "$3480", 4)]
    [DataRow(0xfd, "$3480,x", 4)]
    [DataRow(0xf9, "$3480,y", 4)]
    [DataRow(0xef, "$013480", 5)]
    [DataRow(0xff, "$013480,x", 5)]
    [DataRow(0xe3, "$05,s", 4)]
    [DataRow(0xf3, "($05,s),y", 7)]
    public Task AddressModes(int opcode, string mode, int cycles) => _instruction.Test(opcode, mode, cycles);

    [TestMethod]
    [DataRow(Mode.Emulation, "C", 0x1200, 0x01, 0x12ff, "N")]
    [DataRow(Mode.A8X8, "C", 0x1200, 0x01, 0x12ff, "N")]
    [DataRow(Mode.A8X8, "C", 0x1280, 0x01, 0x127f, "VC")]
    [DataRow(Mode.A8X8, "C", 0x1201, 0x01, 0x1200, "ZC")]
    [DataRow(Mode.A8X8, "", 0x1205, 0x01, 0x1203, "C")]
    [DataRow(Mode.A16X16, "C", 0x0000, 0x0001, 0xffff, "N")]
    [DataRow(Mode.A16X16, "C", 0x8000, 0x0001, 0x7fff, "VC")]
    [DataRow(Mode.A16X16, "C", 0x0100, 0x0001, 0x00ff, "C")]
    [DataRow(Mode.A16X16, "C", 0x1234, 0x1234, 0x0000, "ZC")]
    [DataRow(Mode.A16X16, "", 0x1234, 0x1233, 0x0000, "ZC")]
    [DataRow(Mode.Emulation, "DC", 0x1200, 0x01, 0x1299, "ND")]
    [DataRow(Mode.A8X8, "DC", 0x1200, 0x01, 0x1299, "ND")]
    [DataRow(Mode.A16X16, "DC", 0x2000, 0x0001, 0x1999, "DC")]
    [DataRow(Mode.A16X16, "D", 0x2000, 0x1999, 0x0000, "DZC")]
    public Task Values(Mode mode, string flags, int a, int operand, int result, string resultFlags) =>
        Code816.Immediate("sbc", mode, flags, a, operand, result, resultFlags);
}
