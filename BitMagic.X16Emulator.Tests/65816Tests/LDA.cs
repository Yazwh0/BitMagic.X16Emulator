namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class LDA
{
    private static readonly MemoryInstruction _instruction = new("lda", MemoryUse.Read)
    {
        Setup = cpu =>
        {
            cpu.A = 0x1a21;
        },
        Memory = 0x8765,
        With8Bits = new() { A = 0x1a65 },
        With16Bits = new() { A = 0x8765, Flags = "N" }
    };

    [TestMethod]
    [DataRow(0xa9, "#", 2)]
    [DataRow(0xa5, "$12", 3)]
    [DataRow(0xb5, "$12,x", 4)]
    [DataRow(0xb2, "($12)", 5)]
    [DataRow(0xa7, "[$12]", 6)]
    [DataRow(0xa1, "($12,x)", 6)]
    [DataRow(0xb1, "($12),y", 5)]
    [DataRow(0xb7, "[$12],y", 6)]
    [DataRow(0xad, "$3480", 4)]
    [DataRow(0xbd, "$3480,x", 4)]
    [DataRow(0xb9, "$3480,y", 4)]
    [DataRow(0xaf, "$013480", 5)]
    [DataRow(0xbf, "$013480,x", 5)]
    [DataRow(0xa3, "$05,s", 4)]
    [DataRow(0xb3, "($05,s),y", 7)]
    public Task AddressModes(int opcode, string mode, int cycles) => _instruction.Test(opcode, mode, cycles);

    [TestMethod]
    [DataRow(Mode.Emulation, "", 0x1234, 0x00, 0x1200, "Z")]
    [DataRow(Mode.A8X8, "", 0x1234, 0x00, 0x1200, "Z")]
    [DataRow(Mode.A8X8, "VC", 0x1234, 0x80, 0x1280, "NVC")]
    [DataRow(Mode.A16X16, "", 0x1234, 0x0000, 0x0000, "Z")]
    [DataRow(Mode.A16X16, "", 0x1234, 0x0080, 0x0080, "")]
    [DataRow(Mode.A16X16, "", 0x1234, 0x8000, 0x8000, "N")]
    public Task Values(Mode mode, string flags, int a, int operand, int result, string resultFlags) =>
        Code816.Immediate("lda", mode, flags, a, operand, result, resultFlags);
}
