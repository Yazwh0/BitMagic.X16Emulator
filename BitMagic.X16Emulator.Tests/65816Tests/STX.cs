namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class STX
{
    private static readonly MemoryInstruction _instruction = new("stx", MemoryUse.Write)
    {
        Index = true,
        Setup = cpu =>
        {
            cpu.X = 0x1a21;
            cpu.SetFlags("NVC");
        },
        Memory = 0x8765,
        With8Bits = new() { Memory = 0x8721, Flags = "NVC" },
        With16Bits = new() { Memory = 0x1a21, Flags = "NVC" }
    };

    [TestMethod]
    [DataRow(0x86, "$12", 3)]
    [DataRow(0x96, "$12,y", 4)]
    [DataRow(0x8e, "$3480", 4)]
    public Task AddressModes(int opcode, string mode, int cycles) => _instruction.Test(opcode, mode, cycles);
}
