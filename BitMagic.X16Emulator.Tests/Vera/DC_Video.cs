using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Vera;

[TestClass]
public class DC_Video
{
    [TestMethod]
    public async Task Layer0_Enable()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DC_VIDEO
                stp")
            .Setup(e => e.A = 0b00010000)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(true, emulator.Vera.Layer0Enable);
        Assert.AreEqual(false, emulator.Vera.Layer1Enable);
        Assert.AreEqual(false, emulator.Vera.SpriteEnable);

        Assert.AreEqual(0b00010000, emulator.Memory[0x9F29]);
    }

    [TestMethod]
    public async Task Layer1_Enable()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DC_VIDEO
                stp")
            .Setup(e => e.A = 0b00100000)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(false, emulator.Vera.Layer0Enable);
        Assert.AreEqual(true, emulator.Vera.Layer1Enable);
        Assert.AreEqual(false, emulator.Vera.SpriteEnable);

        Assert.AreEqual(0b00100000, emulator.Memory[0x9F29]);
    }

    [TestMethod]
    public async Task Sprites_Enable()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DC_VIDEO
                stp")
            .Setup(e => e.A = 0b01000000)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(false, emulator.Vera.Layer0Enable);
        Assert.AreEqual(false, emulator.Vera.Layer1Enable);
        Assert.AreEqual(true, emulator.Vera.SpriteEnable);

        Assert.AreEqual(0b01000000, emulator.Memory[0x9F29]);
    }

    [TestMethod]
    public async Task AllSet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DC_VIDEO
                stp")
            .Setup(e => e.A = 0xff)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(true, emulator.Vera.Layer0Enable);
        Assert.AreEqual(true, emulator.Vera.Layer1Enable);
        Assert.AreEqual(true, emulator.Vera.SpriteEnable);

        Assert.AreEqual(0b01111111, emulator.Memory[0x9F29]);
    }

    [TestMethod]
    public async Task CurrentField_Odd()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sei
                lda #$11        ; set video output to some test value
                sta DC_VIDEO
                lda #11
                sta IRQLINE_L
                lda #$2         ; line interrupts
                sta IEN
                wai
                lda DC_VIDEO
                stp").Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0b10010001, emulator.Memory[0x9f29]);
        Assert.AreEqual(0b10010001, emulator.A);
    }

    [TestMethod]
    public async Task CurrentField_Odd_2Frames()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sei
                lda #$11        ; set video output to some test value
                sta DC_VIDEO
                lda #11
                sta IRQLINE_L
                lda #$2         ; line interrupts
                sta IEN
                wai
                sta ISR
                wai
                lda DC_VIDEO
                stp").Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0b10010001, emulator.Memory[0x9f29]);
        Assert.AreEqual(0b10010001, emulator.A);
    }

    [TestMethod]
    public async Task CurrentField_Even()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sei
                lda #$11        ; set video output to some test value
                sta DC_VIDEO
                lda #12
                sta IRQLINE_L
                lda #$2         ; line interrupts
                sta IEN
                wai
                lda DC_VIDEO
                stp").Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0b00010001, emulator.Memory[0x9f29]);
        Assert.AreEqual(0b00010001, emulator.A);
    }

    [TestMethod]
    public async Task CurrentField_Even_2Frames()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sei
                lda #$11        ; set video output to some test value
                sta DC_VIDEO
                lda #12
                sta IRQLINE_L
                lda #$2         ; line interrupts
                sta IEN
                wai
                sta ISR
                wai
                lda DC_VIDEO
                stp").Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0b00010001, emulator.Memory[0x9f29]);
        Assert.AreEqual(0b00010001, emulator.A);
    }
}