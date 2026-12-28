using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Via;

[TestClass]
public class Ifr
{
    [TestMethod]
    public async Task Ifr_Clear()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta $9f0d
                stp")
            .Setup(e =>
            {
                e.Memory[0x9f0d] = 0x01;
                e.A = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x00, emulator.Memory[0x9f0d]);
    }

    [TestMethod]
    public async Task Ifr_ClearAll()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta $9f0d
                stp")
            .Setup(e =>
            {
                e.Memory[0x9f0d] = 0x7f;
                e.A = 0x7f;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x00, emulator.Memory[0x9f0d]);
    }

    [TestMethod]
    public async Task Ifr_ClearOne()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta $9f0d
                stp")
            .Setup(e =>
            {
                e.Memory[0x9f0e] = 0xff;      // every interrupt enabled, so bit 7 shows them
                e.InterruptDisable = true;       // the interrupts are enabled, so keep the CPU out
                e.Memory[0x9f0d] = 0x7f;
                e.A = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0xfe, emulator.Memory[0x9f0d]);
    }

    [TestMethod]
    public async Task Ifr_HighBitIgnored()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta $9f0d
                stp")
            .Setup(e =>
            {
                e.Memory[0x9f0e] = 0xff;      // every interrupt enabled, so bit 7 shows them
                e.InterruptDisable = true;       // the interrupts are enabled, so keep the CPU out
                e.Memory[0x9f0d] = 0x7f;
                e.A = 0x80;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0xff, emulator.Memory[0x9f0d]);
    }

    [TestMethod]
    public async Task Ifr_HighBitNotClearable()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta $9f0d
                stp")
            .Setup(e =>
            {
                e.Memory[0x9f0e] = 0xff;      // every interrupt enabled, so bit 7 shows them
                e.InterruptDisable = true;       // the interrupts are enabled, so keep the CPU out
                e.Memory[0x9f0d] = 0xff;
                e.A = 0x80;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0xff, emulator.Memory[0x9f0d]);
    }

    // Bit 7 shows the IRQ: set when a flag is set that's also enabled in IER (W65C22 datasheet), not for any flag
    [TestMethod]
    public async Task Ifr_HighBit_OnlyForEnabledFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda $9f0d
                sta $02
                lda #$c0                ; enable T1
                sta $9f0e
                lda $9f0d
                sta $03
                lda #$40                ; disable T1
                sta $9f0e
                lda $9f0d
                sta $04
                stp")
            .Setup(e =>
            {
                e.Memory[0x9f0d] = 0x41;     // T1 and CA2
                e.Memory[0x9f0e] = 0x80;     // none enabled
                e.InterruptDisable = true;   // T1 gets enabled, so keep the CPU out
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x41, emulator.Memory[0x02], "Nothing enabled, so no bit 7");
        Assert.AreEqual(0xc1, emulator.Memory[0x03], "T1 enabled, so bit 7");
        Assert.AreEqual(0x41, emulator.Memory[0x04], "T1 disabled again, so no bit 7");
    }

    // clearing the only enabled flag clears bit 7, though another flag is still set
    [TestMethod]
    public async Task Ifr_HighBit_ClearedWithTheEnabledFlag()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta $9f0d
                stp")
            .Setup(e =>
            {
                e.Memory[0x9f0d] = 0x41;     // T1 and CA2
                e.Memory[0x9f0e] = 0xc0;     // T1 enabled
                e.InterruptDisable = true;       // the interrupts are enabled, so keep the CPU out
                e.A = 0x40;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x01, emulator.Memory[0x9f0d]);
    }
}
