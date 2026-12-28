namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class LDX
{
    private static readonly MemoryInstruction _instruction = new("ldx", MemoryUse.Read)
    {
        Index = true,
        Memory = 0x8765,
        With8Bits = new() { X = 0x0065 },
        With16Bits = new() { X = 0x8765, Flags = "N" }
    };

    [TestMethod]
    [DataRow(0xa2, "#", 2)]
    [DataRow(0xa6, "$12", 3)]
    [DataRow(0xb6, "$12,y", 4)]
    [DataRow(0xae, "$3480", 4)]
    [DataRow(0xbe, "$3480,y", 4)]
    public Task AddressModes(int opcode, string mode, int cycles) => _instruction.Test(opcode, mode, cycles);
}
