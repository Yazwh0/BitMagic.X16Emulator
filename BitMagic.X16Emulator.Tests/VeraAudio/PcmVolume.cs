using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Vera.Audio;

[TestClass]
public class PcmVolume
{
    [TestMethod]
    public async Task Set0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta AUDIO_CTRL
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.VeraAudio.PcmVolume = 1;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0u, emulator.VeraAudio.PcmVolume);
    }

    [TestMethod]
    public async Task Set1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta AUDIO_CTRL
                stp")
            .Setup(e => e.A = 0x01)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(1u, emulator.VeraAudio.PcmVolume);
    }

    [TestMethod]
    public async Task Set15()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta AUDIO_CTRL
                stp")
            .Setup(e => e.A = 0x0f)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(64u, emulator.VeraAudio.PcmVolume);
    }

    [TestMethod]
    public async Task SetSideeffects()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta AUDIO_CTRL
                stp")
            .Setup(e => e.A = 0xf1)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(1u, emulator.VeraAudio.PcmVolume);
    }
}