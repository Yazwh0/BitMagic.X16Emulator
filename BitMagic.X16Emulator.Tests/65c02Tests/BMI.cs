using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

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

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x30)
            .Is(Registers.A, 0xff)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x816, cycles: 5) // 3 for bne + 2 for lda
            .AssertNoOtherChangesExceptIo();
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

        run.Compare()
            .Is(MemoryAreas.Ram, 0x0010, 0x80)
            .Is(Registers.A, 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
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

        run.Compare()
            .Is(MemoryAreas.Ram, 0x8a0, 0x30)
            .Is(Registers.A, 0xff)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x903, cycles: 9) // 3 for bne + 2 for lda + 1 page change, + 3 for jmp
            .AssertNoOtherChangesExceptIo();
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

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x30)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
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

        run.Compare()
            .Is(MemoryAreas.Ram, 0x816, 0x30)
            .Is(Registers.A, 0xff)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x816, cycles: 8) // 3 for bne + 2 for lda + 3 for jmp
            .AssertNoOtherChangesExceptIo();
    }
}