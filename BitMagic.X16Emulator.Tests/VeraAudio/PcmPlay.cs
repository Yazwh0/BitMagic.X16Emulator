using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Vera.Audio;

[TestClass]
public class PcmPlay
{
    [TestMethod]
    public async Task DoNothing()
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
                e.VeraAudio.PcmSampleRate = 0x0; // do nothing
                e.VeraAudio.PcmBuffer[0] = 0xab;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x00, emulator.AudioOutputBuffer[0]);
        Assert.AreEqual(0x00, emulator.AudioOutputBuffer[1]);
    }

    [TestMethod]
    public async Task Play_8bitMono()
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
                e.VeraAudio.PcmVolume = 0x01;
                e.VeraAudio.PcmBuffer[0] = 0xab;
                e.VeraAudio.PcmBufferCount = 1;
            })
            .Run();
        var emulator = run.Emulator;

        // samples are signed, shifted up to 16 bit, then scaled by volume / 64, as Play_8bitMono_16Volume at 64
        Assert.AreEqual(unchecked((short)0xab00) * 1 >> 6, emulator.AudioOutputBuffer[0]);
        Assert.AreEqual(unchecked((short)0xab00) * 1 >> 6, emulator.AudioOutputBuffer[1]);
    }

    [TestMethod]
    public async Task Play_8bitMono_16Volume()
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
                e.VeraAudio.PcmVolume = 64;    // max volume
                e.VeraAudio.PcmBuffer[0] = 0xab;
                e.VeraAudio.PcmBufferCount = 1;
            })
            .Run();
        var emulator = run.Emulator;

        // ((0xab << 8) * 128) >> 7 = 0xab00
        Assert.AreEqual(unchecked((short)0xab00), emulator.AudioOutputBuffer[0]);
        Assert.AreEqual(unchecked((short)0xab00), emulator.AudioOutputBuffer[1]);
    }

    [TestMethod]
    public async Task AddThenPlay()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta AUDIO_DATA
                nop
                nop
                nop
                nop
                nop
                nop
                stp")
            .Setup(e =>
            {
                e.VeraAudio.PcmBufferWrite = 0;
                e.VeraAudio.PcmSampleRate = 0x80; // max
                e.VeraAudio.PcmVolume = 64;    // max volume
                e.A = 0xab;
                e.Clock_AudioNext = 10;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(unchecked((short)0xab00), emulator.AudioOutputBuffer[0]);
        Assert.AreEqual(unchecked((short)0xab00), emulator.AudioOutputBuffer[1]);
    }
}