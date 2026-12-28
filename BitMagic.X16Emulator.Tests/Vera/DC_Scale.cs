using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Vera;

[TestClass]
public class DC_Scale
{
    [TestMethod]
    public async Task DC_HScale()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DC_HSCALE
                stp")
            .Setup(e => e.A = 0b01000000)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0b01000000, emulator.Memory[0x9F2A]);
        Assert.AreEqual((UInt32)0x08000, emulator.Vera.Dc_HScale);
    }

    [TestMethod]
    public async Task DC_VScale()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DC_VSCALE
                stp")
            .Setup(e => e.A = 0b01000000)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0b01000000, emulator.Memory[0x9F2B]);
        Assert.AreEqual((UInt32)0x08000, emulator.Vera.Dc_VScale);
    }
}