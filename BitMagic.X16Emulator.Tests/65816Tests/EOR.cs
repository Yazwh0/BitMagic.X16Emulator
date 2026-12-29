namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class EOR
{
    private static readonly MemoryInstruction _instruction = new("eor", MemoryUse.Read)
    {
        Setup = cpu =>
        {
            cpu.A = 0x1a21;
        },
        Memory = 0x8765,
        With8Bits = new() { A = 0x1a44 },
        With16Bits = new() { A = 0x9d44, Flags = "N" }
    };

    [TestMethod]
    [DataRow(0x49, "#", 2)]
    [DataRow(0x45, "$12", 3)]
    [DataRow(0x55, "$12,x", 4)]
    [DataRow(0x52, "($12)", 5)]
    [DataRow(0x47, "[$12]", 6)]
    [DataRow(0x41, "($12,x)", 6)]
    [DataRow(0x51, "($12),y", 5)]
    [DataRow(0x57, "[$12],y", 6)]
    [DataRow(0x4d, "$3480", 4)]
    [DataRow(0x5d, "$3480,x", 4)]
    [DataRow(0x59, "$3480,y", 4)]
    [DataRow(0x4f, "$013480", 5)]
    [DataRow(0x5f, "$013480,x", 5)]
    [DataRow(0x43, "$05,s", 4)]
    [DataRow(0x53, "($05,s),y", 7)]
    public Task AddressModes(int opcode, string mode, int cycles) => _instruction.Test(opcode, mode, cycles);

    [TestMethod]
    [DataRow(Mode.Emulation, "", 0x1255, 0x55, 0x1200, "Z")]
    [DataRow(Mode.A8X8, "", 0x1255, 0x55, 0x1200, "Z")]
    [DataRow(Mode.A8X8, "", 0x1255, 0xff, 0x12aa, "N")]
    [DataRow(Mode.A16X16, "", 0x1255, 0x1255, 0x0000, "Z")]
    [DataRow(Mode.A16X16, "", 0x00ff, 0x80ff, 0x8000, "N")]
    [DataRow(Mode.A16X16, "", 0x0000, 0x0080, 0x0080, "")]
    public Task Values(Mode mode, string flags, int a, int operand, int result, string resultFlags) =>
        Code816.Immediate("eor", mode, flags, a, operand, result, resultFlags);
}
