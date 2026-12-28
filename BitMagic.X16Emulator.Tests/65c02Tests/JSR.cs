using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class JSR
{
    [TestMethod]
    public async Task Jsr()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jsr test
                stp
                .org $850
                .test:
                stp
                ")
            .Setup(e => e.StackPointer = 0x1ff)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x20, emulator.Memory[0x810]);

        // Stack
        Assert.AreEqual(0x12, emulator.Memory[0x1fe]);
        Assert.AreEqual(0x08, emulator.Memory[0x1ff]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x851, 6, 0x1fd);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Jsr_RomBank()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jsr $c000
                stp
                ")
            .Setup(e =>
            {
                e.StackPointer = 0x1ff;
                e.RomBank[0x00] = 0xdb;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0xc001);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Jsr_RomBank_Change()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                sta $01
                jsr $c000
                stp
                ")
            .Setup(e =>
            {
                e.StackPointer = 0x1ff;
                e.RomBank[0x4000] = 0xdb;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x01, 0x00, 0x00, 0xc001);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Jsr_RamBank()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jsr $a000
                stp
                ")
            .Setup(e =>
            {
                e.StackPointer = 0x1ff;
                e.RamBank[0x00] = 0xdb;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0xa001);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Jsr_RamBank_Change()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                sta $00
                jsr $a000
                stp
                ")
            .Setup(e =>
            {
                e.StackPointer = 0x1ff;
                e.RamBank[0x2000] = 0xdb;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x01, 0x00, 0x00, 0xa001);
        emulator.AssertFlags(false, false, false, false);
    }
}