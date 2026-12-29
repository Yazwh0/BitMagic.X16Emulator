namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class TRB
{
    private static readonly MemoryInstruction _instruction = new("trb", MemoryUse.Modify)
    {
        Setup = cpu =>
        {
            cpu.A = 0x1a21;
            cpu.SetFlags("NVC");
        },
        Memory = 0x8765,
        With8Bits = new() { Memory = 0x8744, Flags = "NVC" },
        With16Bits = new() { Memory = 0x8544, Flags = "NVC" }
    };

    [TestMethod]
    [DataRow(0x14, "$12", 5)]
    [DataRow(0x1c, "$3480", 6)]
    public Task AddressModes(int opcode, string mode, int cycles) => _instruction.Test(opcode, mode, cycles);

    [TestMethod]
    [DataRow(0x14, Mode.A8X8, 0x877a, "Z")]
    [DataRow(0x14, Mode.A16X16, 0x057a, "")]
    public async Task NoneSet(int opcode, Mode mode, int result, string flags)
    {
        // the low byte has none of A's bits, so it's only not zero with 16
        using var run = await Code816.Run(mode, "trb $12", cpu => cpu.A = 0x8285, e => e.Write(0x12, 0x7a, 0x87), opcode);

        run.Compare()
            .IsWord(0x12, result)
            .Flags(flags)
            .AssertNoOtherChangesExceptIo();
    }
}
