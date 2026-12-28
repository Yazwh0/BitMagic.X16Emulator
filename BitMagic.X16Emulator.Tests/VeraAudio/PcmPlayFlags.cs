using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Vera.Audio;

[TestClass]
public class PcmPlayFlags
{
    [TestMethod]
    public async Task NotEmpty_8bitMono()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                nop
                nop
                stp")
            .Setup(e =>
            {
                e.VeraAudio.PcmBufferWrite = 2;
                e.VeraAudio.PcmSampleRate = 0x80; // max
                e.VeraAudio.PcmBufferCount = 2;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(1u, emulator.VeraAudio.PcmBufferRead);
        Assert.AreEqual((byte)0b00000000, emulator.Memory[0x9f3b]);
    }

    [TestMethod]
    public async Task Empty_8bitMono()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                nop
                nop
                stp")
            .Setup(e =>
            {
                e.VeraAudio.PcmBufferWrite = 1;
                e.VeraAudio.PcmSampleRate = 0x80; // max
                e.VeraAudio.PcmBufferCount = 1;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(1u, emulator.VeraAudio.PcmBufferRead);
        Assert.AreEqual(0u, emulator.VeraAudio.PcmBufferCount);
        Assert.AreEqual((byte)0b01000000, emulator.Memory[0x9f3b]);
    }

    [TestMethod]
    public async Task Empty_8bitMono_Wrap()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                nop
                nop
                stp")
            .Setup(e =>
            {
                e.VeraAudio.PcmBufferWrite = 0xfff;
                e.VeraAudio.PcmBufferWrite = 0;
                e.VeraAudio.PcmSampleRate = 0x80; // max
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0u, emulator.VeraAudio.PcmBufferRead);
        Assert.AreEqual((byte)0b01000000, emulator.Memory[0x9f3b]);
    }
}