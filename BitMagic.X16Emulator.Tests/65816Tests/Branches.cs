namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class Branches
{
    [TestMethod]
    [DataRow(0x10, "bpl", "VZC", "N")]
    [DataRow(0x30, "bmi", "N", "VZC")]
    [DataRow(0x50, "bvc", "NZC", "V")]
    [DataRow(0x70, "bvs", "V", "NZC")]
    [DataRow(0x90, "bcc", "NVZ", "C")]
    [DataRow(0xb0, "bcs", "C", "NVZ")]
    [DataRow(0xd0, "bne", "NVC", "Z")]
    [DataRow(0xf0, "beq", "Z", "NVC")]
    [DataRow(0x80, "bra", "", null)]
    public async Task Branch(int opcode, string name, string taken, string? notTaken)
    {
        foreach (var mode in Enum.GetValues<Mode>())
        {
            using (var run = await Code816.Run(mode, $"{name} there\nstp\n.there:", cpu => cpu.SetFlags(taken), opcode: opcode))
                run.Compare()
                    .Flags(taken)
                    .StoppedAt(0x814, cycles: 3)
                    .AssertNoOtherChangesExceptIo();

            // to another page takes one more, but only in emulation mode
            using (var run = await Code816.Run(mode, $"{name} $7f0", cpu => cpu.SetFlags(taken), e => e.Write(0x7f0, 0xdb)))
                run.Compare()
                    .Flags(taken)
                    .StoppedAt(0x7f1, cycles: mode == Mode.Emulation ? 4 : 3)
                    .AssertNoOtherChangesExceptIo();

            if (notTaken == null)
                continue;

            using (var run = await Code816.Run(mode, $"{name} there\nstp\n.there:", cpu => cpu.SetFlags(notTaken)))
                run.Compare()
                    .Flags(notTaken)
                    .StoppedAt(0x813, cycles: 2)
                    .AssertNoOtherChangesExceptIo();
        }
    }

    [TestMethod]
    [DataRow(0x82, Mode.Emulation, 0x4000)]
    [DataRow(0x82, Mode.A16X16, 0x4000)]
    [DataRow(0x82, Mode.A16X16, 0x0400)]
    public async Task Brl(int opcode, Mode mode, int address)
    {
        using var run = await Code816.Run(mode, $"brl ${address:x4}", setup: e => e.Write(address, 0xdb), opcode: opcode);

        run.Compare()
            .Flags("")
            .StoppedAt(address + 1, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    // more than half way is the other way, through 0. The compiler won't, so it's as bytes.
    [TestMethod]
    [DataRow(0x82, Mode.Emulation)]
    [DataRow(0x82, Mode.A16X16)]
    public async Task Brl_Wraps(int opcode, Mode mode)
    {
        using var run = await Code816.Run(mode, ".byte $82, $ed, $87", setup: e => e.Write(0x9000, 0xdb), opcode: opcode);

        run.Compare()
            .Flags("")
            .StoppedAt(0x9001, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }
}
