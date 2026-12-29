using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class BPL
{
    [TestMethod]
    public async Task Bpl_Jump_Forward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bpl exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e => e.Negative = false)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x10)
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x816, cycles: 5) // 3 for bne + 2 for lda
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Bpl_Jump_Forward_Far()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $8a0
                .org $8a0
                bpl exit
                stp
                .org $900
            .exit:
                lda #$10
                stp")
            .Setup(e => e.Negative = false)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x8a0, 0x10)
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x903, cycles: 9) // 3 for bne + 2 for lda + 1 page change, + 3 for jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Bpl_NoJump()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bpl exit
                stp
            .exit:
                lda #$ff
                stp")
            .Setup(e => e.Negative = true)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x10)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Bpl_Jump_Backward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp test
            .exit:
                lda #$10
                stp
            .test:
                bpl exit
                stp")
            .Setup(e => e.Negative = false)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x816, 0x10)
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x816, cycles: 8) // 3 for bne + 2 for lda + 3 for jmp
            .AssertNoOtherChangesExceptIo();
    }
}