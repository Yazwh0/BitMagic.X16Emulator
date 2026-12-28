using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Vera;

[TestClass]
public class DisplayRegisters
{
    [TestMethod]
    public async Task DC_HStart()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DC_HSTART 
                stp")
            .Setup(e =>
            {
                e.Vera.DcSel = 1;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(false, emulator.Vera.Layer0Enable);
        Assert.AreEqual(false, emulator.Vera.Layer1Enable);
        Assert.AreEqual(false, emulator.Vera.SpriteEnable);
        Assert.AreEqual(0x3fc, emulator.Vera.Dc_HStart);

        Assert.AreEqual(0xff, emulator.Memory[0x9F29]);
    }

    [TestMethod]
    public async Task DC_HStop()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DC_HSTOP  
                stp")
            .Setup(e =>
            {
                e.Vera.DcSel = 1;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x3fc, emulator.Vera.Dc_HStop);

        Assert.AreEqual(0xff, emulator.Memory[0x9F2a]);
    }

    [TestMethod]
    public async Task DC_VStart()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DC_VSTART
                stp")
            .Setup(e =>
            {
                e.Vera.DcSel = 1;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x1fe, emulator.Vera.Dc_VStart);

        Assert.AreEqual(0xff, emulator.Memory[0x9F2b]);
    }

    [TestMethod]
    public async Task DC_VStop()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DC_VSTOP
                stp")
            .Setup(e =>
            {
                e.Vera.DcSel = 1;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x00, emulator.Vera.Dc_Border);
        Assert.AreEqual(0x1fe, emulator.Vera.Dc_VStop);

        Assert.AreEqual(0xff, emulator.Memory[0x9F2c]);
    }

    [TestMethod]
    public async Task DC_Border()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DC_BORDER
                stp")
            .Setup(e =>
            {
                e.Vera.DcSel = 0;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0xff, emulator.Vera.Dc_Border);
        Assert.AreEqual(480, emulator.Vera.Dc_VStop);

        Assert.AreEqual(0xff, emulator.Memory[0x9F2c]);
    }
}