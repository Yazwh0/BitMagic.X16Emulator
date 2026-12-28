using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Vera.Audio;

[TestClass]
public class PcmMode
{
    [TestMethod]
    public async Task Set1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta AUDIO_CTRL
                stp")
            .Setup(e => e.A = 0x10)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(1u, emulator.VeraAudio.PcmMode);
    }

    [TestMethod]
    public async Task Set2()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta AUDIO_CTRL
                stp")
            .Setup(e => e.A = 0x20)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(2u, emulator.VeraAudio.PcmMode);
    }

    [TestMethod]
    public async Task Set3()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta AUDIO_CTRL
                stp")
            .Setup(e => e.A = 0x30)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(3u, emulator.VeraAudio.PcmMode);
    }

    [TestMethod]
    public async Task SetSideEffects()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta AUDIO_CTRL
                stp")
            .Setup(e =>
            {
                e.A = 0xcf;
                e.VeraAudio.PcmMode = 1;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0u, emulator.VeraAudio.PcmMode);
    }
}