namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class STZ
{
    private static readonly MemoryInstruction _instruction = new("stz", MemoryUse.Write)
    {
        Setup = cpu =>
        {
            cpu.SetFlags("NVC");
        },
        Memory = 0x8765,
        With8Bits = new() { Memory = 0x8700, Flags = "NVC" },
        With16Bits = new() { Memory = 0x0000, Flags = "NVC" }
    };

    [TestMethod]
    [DataRow(0x64, "$12", 3)]
    [DataRow(0x74, "$12,x", 4)]
    [DataRow(0x9c, "$3480", 4)]
    [DataRow(0x9e, "$3480,x", 5)]
    public Task AddressModes(int opcode, string mode, int cycles) => _instruction.Test(opcode, mode, cycles);
}
