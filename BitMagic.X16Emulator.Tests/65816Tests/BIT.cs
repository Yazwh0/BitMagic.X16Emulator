namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class BIT
{
    private static readonly MemoryInstruction _instruction = new("bit", MemoryUse.Read)
    {
        Setup = cpu =>
        {
            cpu.A = 0x1a18;
        },
        Memory = 0x8765,
        With8Bits = new() { Flags = "VZ" },
        With16Bits = new() { Flags = "N" }
    };

    [TestMethod]
    [DataRow(0x24, "$12", 3)]
    [DataRow(0x34, "$12,x", 4)]
    [DataRow(0x2c, "$3480", 4)]
    [DataRow(0x3c, "$3480,x", 4)]
    public Task AddressModes(int opcode, string mode, int cycles) => _instruction.Test(opcode, mode, cycles);

    // an immediate only changes Z
    private static readonly MemoryInstruction _immediate = new("bit", MemoryUse.Read)
    {
        Setup = cpu =>
        {
            cpu.A = 0x1a18;
            cpu.SetFlags("NC");
        },
        Memory = 0x8765,
        With8Bits = new() { Flags = "NZC" },
        With16Bits = new() { Flags = "NC" }
    };

    [TestMethod]
    [DataRow(0x89, "#", 2)]
    public Task Immediate(int opcode, string mode, int cycles) => _immediate.Test(opcode, mode, cycles);
}
