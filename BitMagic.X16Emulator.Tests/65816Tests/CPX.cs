namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class CPX
{
    private static readonly MemoryInstruction _instruction = new("cpx", MemoryUse.Read)
    {
        Index = true,
        Setup = cpu =>
        {
            cpu.X = 0x9a65;
        },
        Memory = 0x8765,
        With8Bits = new() { Flags = "ZC" },
        With16Bits = new() { Flags = "C" }
    };

    [TestMethod]
    [DataRow(0xe0, "#", 2)]
    [DataRow(0xe4, "$12", 3)]
    [DataRow(0xec, "$3480", 4)]
    public Task AddressModes(int opcode, string mode, int cycles) => _instruction.Test(opcode, mode, cycles);
}
