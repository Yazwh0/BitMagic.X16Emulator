namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class AND
{
    private static readonly MemoryInstruction _instruction = new("and", MemoryUse.Read)
    {
        Setup = cpu =>
        {
            cpu.A = 0x9ae4;
        },
        Memory = 0x8765,
        With8Bits = new() { A = 0x9a64 },
        With16Bits = new() { A = 0x8264, Flags = "N" }
    };

    [TestMethod]
    [DataRow(0x29, "#", 2)]
    [DataRow(0x25, "$12", 3)]
    [DataRow(0x35, "$12,x", 4)]
    [DataRow(0x32, "($12)", 5)]
    [DataRow(0x27, "[$12]", 6)]
    [DataRow(0x21, "($12,x)", 6)]
    [DataRow(0x31, "($12),y", 5)]
    [DataRow(0x37, "[$12],y", 6)]
    [DataRow(0x2d, "$3480", 4)]
    [DataRow(0x3d, "$3480,x", 4)]
    [DataRow(0x39, "$3480,y", 4)]
    [DataRow(0x2f, "$013480", 5)]
    [DataRow(0x3f, "$013480,x", 5)]
    [DataRow(0x23, "$05,s", 4)]
    [DataRow(0x33, "($05,s),y", 7)]
    public Task AddressModes(int opcode, string mode, int cycles) => _instruction.Test(opcode, mode, cycles);

    [TestMethod]
    [DataRow(Mode.Emulation, "", 0x120f, 0xf0, 0x1200, "Z")]
    [DataRow(Mode.A8X8, "", 0x120f, 0xf0, 0x1200, "Z")]
    [DataRow(Mode.A8X8, "VC", 0x12ff, 0x80, 0x1280, "NVC")]
    [DataRow(Mode.A16X16, "", 0x0ff0, 0xf00f, 0x0000, "Z")]
    [DataRow(Mode.A16X16, "", 0x80ff, 0x8000, 0x8000, "N")]
    [DataRow(Mode.A16X16, "", 0xffff, 0x0080, 0x0080, "")]
    public Task Values(Mode mode, string flags, int a, int operand, int result, string resultFlags) =>
        Code816.Immediate("and", mode, flags, a, operand, result, resultFlags);
}
