using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class BCC
{
    [TestMethod]
    public async Task Jump_Forward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bcc exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e => e.Carry = false)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x90, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x10, 0x00, 0x00, 0x816, 5); // 3 for bne + 2 for lda
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Jump_Forward_Far()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $8a0
                .org $8a0
                bcc exit
                stp
                .org $900
            .exit:
                lda #$10
                stp")
            .Setup(e => e.Carry = false)
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x10, 0x00, 0x00, 0x903, 9); // 3 for bne + 2 for lda + 1 page change, + 3 for jmp
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task NoJump()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bcc exit
                stp
            .exit:
                lda #$ff
                stp")
            .Setup(e => e.Carry = true)
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x813, 2);
        emulator.AssertFlags(false, false, false, true);
    }

    [TestMethod]
    public async Task Jump_Backward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp test
            .exit:
                lda #$10
                stp
            .test:
                bcc exit
                stp")
            .Setup(e => e.Carry = false)
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x10, 0x00, 0x00, 0x816, 8); // 3 for bne + 2 for lda + 3 for jmp
        emulator.AssertFlags(false, false, false, false);
    }
}