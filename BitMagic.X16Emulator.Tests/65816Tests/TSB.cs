namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class TSB
{
    private static readonly MemoryInstruction _instruction = new("tsb", MemoryUse.Modify)
    {
        Setup = cpu =>
        {
            cpu.A = 0x1a12;
            cpu.SetFlags("NVC");
        },
        Memory = 0x8765,
        With8Bits = new() { Memory = 0x8777, Flags = "NVZC" },
        With16Bits = new() { Memory = 0x9f77, Flags = "NVC" }
    };

    [TestMethod]
    [DataRow(0x04, "$12", 5)]
    [DataRow(0x0c, "$3480", 6)]
    public Task AddressModes(int opcode, string mode, int cycles) => _instruction.Test(opcode, mode, cycles);
}
