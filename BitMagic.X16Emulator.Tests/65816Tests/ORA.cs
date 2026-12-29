namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class ORA
{
    private static readonly MemoryInstruction _instruction = new("ora", MemoryUse.Read)
    {
        Setup = cpu =>
        {
            cpu.A = 0x1a21;
        },
        Memory = 0x8765,
        With8Bits = new() { A = 0x1a65 },
        With16Bits = new() { A = 0x9f65, Flags = "N" }
    };

    [TestMethod]
    [DataRow(0x09, "#", 2)]
    [DataRow(0x05, "$12", 3)]
    [DataRow(0x15, "$12,x", 4)]
    [DataRow(0x12, "($12)", 5)]
    [DataRow(0x07, "[$12]", 6)]
    [DataRow(0x01, "($12,x)", 6)]
    [DataRow(0x11, "($12),y", 5)]
    [DataRow(0x17, "[$12],y", 6)]
    [DataRow(0x0d, "$3480", 4)]
    [DataRow(0x1d, "$3480,x", 4)]
    [DataRow(0x19, "$3480,y", 4)]
    [DataRow(0x0f, "$013480", 5)]
    [DataRow(0x1f, "$013480,x", 5)]
    [DataRow(0x03, "$05,s", 4)]
    [DataRow(0x13, "($05,s),y", 7)]
    public Task AddressModes(int opcode, string mode, int cycles) => _instruction.Test(opcode, mode, cycles);

    [TestMethod]
    [DataRow(Mode.Emulation, "", 0x1200, 0x00, 0x1200, "Z")]
    [DataRow(Mode.A8X8, "", 0x1200, 0x00, 0x1200, "Z")]
    [DataRow(Mode.A8X8, "", 0x1201, 0x80, 0x1281, "N")]
    [DataRow(Mode.A16X16, "", 0x0000, 0x0000, 0x0000, "Z")]
    [DataRow(Mode.A16X16, "", 0x0080, 0x0001, 0x0081, "")]
    [DataRow(Mode.A16X16, "ZC", 0x0001, 0x8000, 0x8001, "NC")]
    public Task Values(Mode mode, string flags, int a, int operand, int result, string resultFlags) =>
        Code816.Immediate("ora", mode, flags, a, operand, result, resultFlags);
}
