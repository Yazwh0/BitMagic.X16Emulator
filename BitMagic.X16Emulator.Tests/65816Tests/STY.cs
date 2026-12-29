namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class STY
{
    private static readonly MemoryInstruction _instruction = new("sty", MemoryUse.Write)
    {
        Index = true,
        Setup = cpu =>
        {
            cpu.Y = 0x1a21;
            cpu.SetFlags("NVC");
        },
        Memory = 0x8765,
        With8Bits = new() { Memory = 0x8721, Flags = "NVC" },
        With16Bits = new() { Memory = 0x1a21, Flags = "NVC" }
    };

    [TestMethod]
    [DataRow(0x84, "$12", 3)]
    [DataRow(0x94, "$12,x", 4)]
    [DataRow(0x8c, "$3480", 4)]
    public Task AddressModes(int opcode, string mode, int cycles) => _instruction.Test(opcode, mode, cycles);
}
