using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class JMP
{
    [TestMethod]
    public async Task Absolute ()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $900
                stp
                .org $900
                lda #$01
                stp
                ").Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x4c, emulator.Memory[0x810]);
        Assert.AreEqual(0x00, emulator.Memory[0x811]);
        Assert.AreEqual(0x09, emulator.Memory[0x812]);

        // emulation
        emulator.AssertState(0x01, 0x00, 0x00, 0x903, 5); // 3 for JMP, +2 for lda
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Absolute_RomBank()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $c000
                ")
            .Setup(e => e.RomBank[0x00] = 0xdb)
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0xc001);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Absolute_RomBank_Change()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #$01
                sta $01
                jmp $c000
                ")
            .Setup(e => e.RomBank[0x4000] = 0xdb)
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x01, 0x00, 0x00, 0xc001);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Indirect()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp ($a00)
                stp
                .org $900
                lda #$01
                stp
                ")
            .Setup(e =>
            {
                e.Memory[0xa00] = 0x00;
                e.Memory[0xa01] = 0x09;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x6c, emulator.Memory[0x810]);
        Assert.AreEqual(0x00, emulator.Memory[0x811]);
        Assert.AreEqual(0x0a, emulator.Memory[0x812]);

        // emulation
        emulator.AssertState(0x01, 0x00, 0x00, 0x903, 8); // 6 for JMP, +2 for lda
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Indirect_RomBank()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp ($c000)
                stp
                .org $900
                lda #$01
                stp
                ")
            .Setup(e =>
            {
                e.RomBank[0x00] = 0x00;
                e.RomBank[0x01] = 0x09;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x01, 0x00, 0x00, 0x903);
        emulator.AssertFlags(false, false, false, false);
    }


    [TestMethod]
    public async Task Indirect_RomBank_Change()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #$01
                sta $01
                jmp ($c000)
                stp
                .org $900
                lda #$01
                stp
                ")
            .Setup(e =>
            {
                e.RomBank[0x4000] = 0x00;
                e.RomBank[0x4001] = 0x09;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x01, 0x00, 0x00, 0x903);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task IndX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp ($a00,x)
                stp
                .org $900
                lda #$01
                stp
                ")
            .Setup(e =>
            {
                e.X = 0x10;
                e.Memory[0xa10] = 0x00;
                e.Memory[0xa11] = 0x09;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x7c, emulator.Memory[0x810]);
        Assert.AreEqual(0x00, emulator.Memory[0x811]);
        Assert.AreEqual(0x0a, emulator.Memory[0x812]);

        // emulation
        emulator.AssertState(0x01, 0x10, 0x00, 0x903, 8); // 6 for JMP, +2 for lda
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task IndX_RomBank()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp ($c000,x)
                stp
                .org $900
                lda #$01
                stp
                ")
            .Setup(e =>
            {
                e.X = 0x10;
                e.RomBank[0x10] = 0x00;
                e.RomBank[0x11] = 0x09;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x01, 0x10, 0x00, 0x903);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task IndX_RomBank_Change()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #$01
                sta $01
                jmp ($c000,x)
                stp
                .org $900
                lda #$01
                stp
                ")
            .Setup(e =>
            {
                e.X = 0x10;
                e.RomBank[0x4010] = 0x00;
                e.RomBank[0x4011] = 0x09;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x01, 0x10, 0x00, 0x903);
        emulator.AssertFlags(false, false, false, false);
    }
}
