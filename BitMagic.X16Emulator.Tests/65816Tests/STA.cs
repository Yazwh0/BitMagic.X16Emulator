namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class STA
{
    private static readonly MemoryInstruction _instruction = new("sta", MemoryUse.Write)
    {
        Setup = cpu =>
        {
            cpu.A = 0x1a21;
            cpu.SetFlags("NVC");
        },
        Memory = 0x8765,
        With8Bits = new() { Memory = 0x8721, Flags = "NVC" },
        With16Bits = new() { Memory = 0x1a21, Flags = "NVC" }
    };

    [TestMethod]
    [DataRow(0x85, "$12", 3)]
    [DataRow(0x95, "$12,x", 4)]
    [DataRow(0x92, "($12)", 5)]
    [DataRow(0x87, "[$12]", 6)]
    [DataRow(0x81, "($12,x)", 6)]
    [DataRow(0x91, "($12),y", 6)]
    [DataRow(0x97, "[$12],y", 6)]
    [DataRow(0x8d, "$3480", 4)]
    [DataRow(0x9d, "$3480,x", 5)]
    [DataRow(0x99, "$3480,y", 5)]
    [DataRow(0x8f, "$013480", 5)]
    [DataRow(0x9f, "$013480,x", 5)]
    [DataRow(0x83, "$05,s", 4)]
    [DataRow(0x93, "($05,s),y", 7)]
    public Task AddressModes(int opcode, string mode, int cycles) => _instruction.Test(opcode, mode, cycles);
}
