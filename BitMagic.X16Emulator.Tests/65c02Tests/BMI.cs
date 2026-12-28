using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class BMI
{
    [TestMethod]
    public async Task Bmi_Jump_Forward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bmi exit
                stp
            .exit:
                lda #$ff
                stp")
            .Setup(e => e.Negative = true)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x30, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0xff, 0x00, 0x00, 0x816, 5); // 3 for bne + 2 for lda
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task Bmi_FromBit_Jump_Forward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #$80
                sta $10
                bit $10
                bmi exit
                lda #0
                stp
            .exit:
                lda #$ff
                stp")
            .Setup(e => e.Negative = false)
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0xff, 0x00, 0x00);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task Bmi_Jump_Forward_Far()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $8a0
                .org $8a0
                bmi exit
                stp
                .org $900
            .exit:
                lda #$ff
                stp")
            .Setup(e => e.Negative = true)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x30, emulator.Memory[0x8a0]);

        // emulation
        emulator.AssertState(0xff, 0x00, 0x00, 0x903, 9); // 3 for bne + 2 for lda + 1 page change, + 3 for jmp
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task Bmi_NoJump()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bmi exit
                stp
            .exit:
                lda #$ff
                stp")
            .Setup(e => e.Negative = false)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x30, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x813, 2);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Bmi_Jump_Backward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp test
            .exit:
                lda #$ff
                stp
            .test:
                bmi exit
                stp")
            .Setup(e => e.Negative = true)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x30, emulator.Memory[0x816]);

        // emulation
        emulator.AssertState(0xff, 0x00, 0x00, 0x816, 8); // 3 for bne + 2 for lda + 3 for jmp
        emulator.AssertFlags(false, true, false, false);
    }
}