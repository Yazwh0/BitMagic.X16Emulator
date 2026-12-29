namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class CMP
{
    private static readonly MemoryInstruction _instruction = new("cmp", MemoryUse.Read)
    {
        Setup = cpu =>
        {
            cpu.A = 0x9a65;
        },
        Memory = 0x8765,
        With8Bits = new() { Flags = "ZC" },
        With16Bits = new() { Flags = "C" }
    };

    [TestMethod]
    [DataRow(0xc9, "#", 2)]
    [DataRow(0xc5, "$12", 3)]
    [DataRow(0xd5, "$12,x", 4)]
    [DataRow(0xd2, "($12)", 5)]
    [DataRow(0xc7, "[$12]", 6)]
    [DataRow(0xc1, "($12,x)", 6)]
    [DataRow(0xd1, "($12),y", 5)]
    [DataRow(0xd7, "[$12],y", 6)]
    [DataRow(0xcd, "$3480", 4)]
    [DataRow(0xdd, "$3480,x", 4)]
    [DataRow(0xd9, "$3480,y", 4)]
    [DataRow(0xcf, "$013480", 5)]
    [DataRow(0xdf, "$013480,x", 5)]
    [DataRow(0xc3, "$05,s", 4)]
    [DataRow(0xd3, "($05,s),y", 7)]
    public Task AddressModes(int opcode, string mode, int cycles) => _instruction.Test(opcode, mode, cycles);

    [TestMethod]
    [DataRow(Mode.Emulation, "", 0x1240, 0x40, 0x1240, "ZC")]
    [DataRow(Mode.A8X8, "", 0x1240, 0x40, 0x1240, "ZC")]
    [DataRow(Mode.A8X8, "C", 0x1240, 0x41, 0x1240, "N")]
    [DataRow(Mode.A8X8, "V", 0x1280, 0x01, 0x1280, "VC")]
    [DataRow(Mode.A16X16, "", 0x1240, 0x1240, 0x1240, "ZC")]
    [DataRow(Mode.A16X16, "", 0x8000, 0x0001, 0x8000, "C")]
    [DataRow(Mode.A16X16, "C", 0x0001, 0x8000, 0x0001, "N")]
    [DataRow(Mode.A16X16, "", 0x0100, 0x0001, 0x0100, "C")]
    public Task Values(Mode mode, string flags, int a, int operand, int result, string resultFlags) =>
        Code816.Immediate("cmp", mode, flags, a, operand, result, resultFlags);
}
