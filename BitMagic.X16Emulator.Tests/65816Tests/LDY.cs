namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class LDY
{
    private static readonly MemoryInstruction _instruction = new("ldy", MemoryUse.Read)
    {
        Index = true,
        Memory = 0x8765,
        With8Bits = new() { Y = 0x0065 },
        With16Bits = new() { Y = 0x8765, Flags = "N" }
    };

    [TestMethod]
    [DataRow(0xa0, "#", 2)]
    [DataRow(0xa4, "$12", 3)]
    [DataRow(0xb4, "$12,x", 4)]
    [DataRow(0xac, "$3480", 4)]
    [DataRow(0xbc, "$3480,x", 4)]
    public Task AddressModes(int opcode, string mode, int cycles) => _instruction.Test(opcode, mode, cycles);
}
