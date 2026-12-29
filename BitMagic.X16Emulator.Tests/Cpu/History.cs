using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Cpu;

[TestClass]
public class History
{
    [TestMethod]
    public async Task HasTheInstructionAndRegisters()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #$05
                sta RAM_BANK
                lda #$07
                sta ROM_BANK
                ldx #$12
                ldy #$80
                sec
                lda $1234
                stp").Run();
        var emulator = run.Emulator;

        // the stp is the last entry, before it's the lda
        var entry = emulator.History[(int)emulator.HistoryPosition - 2];

        Assert.AreEqual(0xad, entry.OpCode);
        Assert.AreEqual(0x1234, entry.Params);
        Assert.AreEqual(0x819 + 4, entry.PC);
        Assert.AreEqual((0x07, 0x12, 0x80), (entry.A, entry.X, entry.Y));
        Assert.AreEqual(0xfd, entry.SP);
        Assert.AreEqual("[N      C]", emulator.Cpu.FlagsText(entry.Flags));
        Assert.AreEqual(5, entry.RamBank);
        Assert.AreEqual(7, entry.RomBank);
    }
}
