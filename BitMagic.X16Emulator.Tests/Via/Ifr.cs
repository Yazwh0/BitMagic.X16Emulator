using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Via;

[TestClass]
public class Ifr
{
    [TestMethod]
    public async Task Ifr_Clear()
    {
        using var emulator = new Emulator();
        emulator.Memory[0x9f0d] = 0x01;
        emulator.A = 0x01;

        await X16TestHelper.Emulate(@"
                .machine CommanderX16R40
                .org $810
                sta $9f0d
                stp",
                emulator);

        Assert.AreEqual(0x00, emulator.Memory[0x9f0d]);
    }

    [TestMethod]
    public async Task Ifr_ClearAll()
    {
        using var emulator = new Emulator();
        emulator.Memory[0x9f0d] = 0x7f;
        emulator.A = 0x7f;

        await X16TestHelper.Emulate(@"
                .machine CommanderX16R40
                .org $810
                sta $9f0d
                stp",
                emulator);

        Assert.AreEqual(0x00, emulator.Memory[0x9f0d]);
    }

    [TestMethod]
    public async Task Ifr_ClearOne()
    {
        using var emulator = new Emulator();
        emulator.Memory[0x9f0e] = 0xff;      // every interrupt enabled, so bit 7 shows them
        emulator.InterruptDisable = true;       // the interrupts are enabled, so keep the CPU out
        emulator.Memory[0x9f0d] = 0x7f;
        emulator.A = 0x01;

        await X16TestHelper.Emulate(@"
                .machine CommanderX16R40
                .org $810
                sta $9f0d
                stp",
                emulator);

        Assert.AreEqual(0xfe, emulator.Memory[0x9f0d]);
    }

    [TestMethod]
    public async Task Ifr_HighBitIgnored()
    {
        using var emulator = new Emulator();
        emulator.Memory[0x9f0e] = 0xff;      // every interrupt enabled, so bit 7 shows them
        emulator.InterruptDisable = true;       // the interrupts are enabled, so keep the CPU out
        emulator.Memory[0x9f0d] = 0x7f;
        emulator.A = 0x80;

        await X16TestHelper.Emulate(@"
                .machine CommanderX16R40
                .org $810
                sta $9f0d
                stp",
                emulator);

        Assert.AreEqual(0xff, emulator.Memory[0x9f0d]);
    }

    [TestMethod]
    public async Task Ifr_HighBitNotClearable()
    {
        using var emulator = new Emulator();
        emulator.Memory[0x9f0e] = 0xff;      // every interrupt enabled, so bit 7 shows them
        emulator.InterruptDisable = true;       // the interrupts are enabled, so keep the CPU out
        emulator.Memory[0x9f0d] = 0xff;
        emulator.A = 0x80;

        await X16TestHelper.Emulate(@"
                .machine CommanderX16R40
                .org $810
                sta $9f0d
                stp",
                emulator);

        Assert.AreEqual(0xff, emulator.Memory[0x9f0d]);
    }

    // Bit 7 shows the IRQ: set when a flag is set that's also enabled in IER (W65C22 datasheet), not for any flag
    [TestMethod]
    public async Task Ifr_HighBit_OnlyForEnabledFlags()
    {
        using var emulator = new Emulator();
        emulator.Memory[0x9f0d] = 0x41;     // T1 and CA2
        emulator.Memory[0x9f0e] = 0x80;     // none enabled
        emulator.InterruptDisable = true;   // T1 gets enabled, so keep the CPU out

        await X16TestHelper.Emulate(@"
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
                stp",
                emulator);

        Assert.AreEqual(0x41, emulator.Memory[0x02], "Nothing enabled, so no bit 7");
        Assert.AreEqual(0xc1, emulator.Memory[0x03], "T1 enabled, so bit 7");
        Assert.AreEqual(0x41, emulator.Memory[0x04], "T1 disabled again, so no bit 7");
    }

    // clearing the only enabled flag clears bit 7, though another flag is still set
    [TestMethod]
    public async Task Ifr_HighBit_ClearedWithTheEnabledFlag()
    {
        using var emulator = new Emulator();
        emulator.Memory[0x9f0d] = 0x41;     // T1 and CA2
        emulator.Memory[0x9f0e] = 0xc0;     // T1 enabled
        emulator.InterruptDisable = true;       // the interrupts are enabled, so keep the CPU out
        emulator.A = 0x40;

        await X16TestHelper.Emulate(@"
                .machine CommanderX16R40
                .org $810
                sta $9f0d
                stp",
                emulator);

        Assert.AreEqual(0x01, emulator.Memory[0x9f0d]);
    }
}
