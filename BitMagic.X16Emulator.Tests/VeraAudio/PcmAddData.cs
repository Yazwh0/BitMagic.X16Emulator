using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Vera.Audio;

[TestClass]
public class PcmData
{
    public const int AUDIO_CTRL = 0x9F3B;

    [TestMethod]
    public async Task Add()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stz AUDIO_RATE
                sta AUDIO_DATA
                stp")
            .Setup(e =>
            {
                e.A = 0xab;
                e.Clock_AudioNext = 10000;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(1u, emulator.VeraAudio.PcmBufferWrite); // one write
        Assert.AreEqual(0u, emulator.VeraAudio.PcmBufferRead); // not yet read
        Assert.AreEqual(0xab, emulator.VeraAudio.PcmBuffer[0]);
        Assert.AreEqual(0x00, emulator.Memory[AUDIO_CTRL]); 
    }

    [TestMethod]
    public async Task Add2()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stz AUDIO_RATE
                sta AUDIO_DATA
                stx AUDIO_DATA
                stp")
            .Setup(e =>
            {
                e.Clock_AudioNext = 10000;
                e.A = 0xab;
                e.X = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(2u, emulator.VeraAudio.PcmBufferWrite); // one write
        Assert.AreEqual(0u, emulator.VeraAudio.PcmBufferRead); // not yet read
        Assert.AreEqual(0xab, emulator.VeraAudio.PcmBuffer[0]);
        Assert.AreEqual(0x12, emulator.VeraAudio.PcmBuffer[1]);
        Assert.AreEqual(0x00, emulator.Memory[AUDIO_CTRL]);
    }

    [TestMethod]
    public async Task AddWrap()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stz AUDIO_RATE
                sta AUDIO_DATA
                stx AUDIO_DATA
                sty AUDIO_DATA
                stp")
            .Setup(e =>
            {
                e.VeraAudio.PcmBufferWrite = 4096 - 2;
                e.VeraAudio.PcmBufferRead = 4090;
                e.Clock_AudioNext = 10000;
                e.A = 0xab;
                e.X = 0x12;
                e.Y = 0x34;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(1u, emulator.VeraAudio.PcmBufferWrite); // three writes, and wrapped
        Assert.AreEqual(4090u, emulator.VeraAudio.PcmBufferRead); // not yet read
        Assert.AreEqual(0xab, emulator.VeraAudio.PcmBuffer[4094]);
        Assert.AreEqual(0x12, emulator.VeraAudio.PcmBuffer[4095]);
        Assert.AreEqual(0x34, emulator.VeraAudio.PcmBuffer[0]);
        Assert.AreEqual(0x00, emulator.Memory[AUDIO_CTRL]);
    }

    [TestMethod]
    public async Task AddWhenFull()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stz AUDIO_RATE
                sta AUDIO_DATA
                stp")
            .Setup(e =>
            {
                e.A = 0xab;
                e.VeraAudio.PcmBufferRead = 1;
                e.VeraAudio.PcmBufferCount = 4096 - 1;
                e.Clock_AudioNext = 10000;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0u, emulator.VeraAudio.PcmBufferWrite); // one write
        Assert.AreEqual(1u, emulator.VeraAudio.PcmBufferRead); // not yet read
        Assert.AreEqual(0x00, emulator.VeraAudio.PcmBuffer[0]); // nothing should be written
        Assert.AreEqual(0x00, emulator.VeraAudio.PcmBuffer[1]); // nothing should be written
        Assert.AreEqual(0x00, emulator.VeraAudio.PcmBuffer[2]); // nothing should be written
        Assert.AreEqual(0x80, emulator.Memory[AUDIO_CTRL]);
    }

    [TestMethod]
    public async Task AddThenFull()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stz AUDIO_RATE
                sta AUDIO_DATA
                stp")
            .Setup(e =>
            {
                e.A = 0xab;
                e.VeraAudio.PcmBufferRead = 2;
                e.VeraAudio.PcmBufferCount = 4096 - 2;
                e.Clock_AudioNext = 10000;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(1u, emulator.VeraAudio.PcmBufferWrite); // one write
        Assert.AreEqual(2u, emulator.VeraAudio.PcmBufferRead); // not yet read
        Assert.AreEqual(0xab, emulator.VeraAudio.PcmBuffer[0]); // we write
        Assert.AreEqual(0x00, emulator.VeraAudio.PcmBuffer[1]); // nothing should be written
        Assert.AreEqual(0x00, emulator.VeraAudio.PcmBuffer[2]);
        Assert.AreEqual(0x80, emulator.Memory[AUDIO_CTRL]);
    }

    [TestMethod]
    public async Task EmptyOnstartup()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Clock_AudioNext = 10000)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x40, emulator.Memory[AUDIO_CTRL]);
    }

    [TestMethod]
    public async Task FullOnstartup()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.VeraAudio.PcmBufferRead = 1;
                e.Clock_AudioNext = 10000;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x80, emulator.Memory[AUDIO_CTRL]);
    }

    [TestMethod]
    public async Task FullOnstartupWrap()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.VeraAudio.PcmBufferRead = 0;
                e.VeraAudio.PcmBufferWrite = 0xfff;
                e.Clock_AudioNext = 10000;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x80, emulator.Memory[AUDIO_CTRL]);
    }
}