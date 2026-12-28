using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class BNE
{
    [TestMethod]
    public async Task Bne_Jump_Forward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bne exit
                stp
            .exit:
                lda #$10
                stp").Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xd0, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x10, 0x00, 0x00, 0x816, 5); // 3 for bne + 2 for lda
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Bne_Jump_Forward_Far()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $8a0
                .org $8a0
                bne exit
                stp
                .org $900
            .exit:
                lda #$10
                stp").Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xd0, emulator.Memory[0x8a0]);

        // emulation
        emulator.AssertState(0x10, 0x00, 0x00, 0x903, 9); // 3 for bne + 2 for lda + 1 page change, + 3 for jmp
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Bne_NoJump()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bne exit
                stp
            .exit:
                lda #$ff
                stp")
            .Setup(e => e.Zero = true)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xd0, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x813, 2);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Bne_Jump_Backward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp test
            .exit:
                lda #$10
                stp
            .test:
                bne exit
                stp").Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xd0, emulator.Memory[0x816]);

        // emulation
        emulator.AssertState(0x10, 0x00, 0x00, 0x816, 8); // 3 for bne + 2 for lda + 3 for jmp
        emulator.AssertFlags(false, false, false, false);
    }
}