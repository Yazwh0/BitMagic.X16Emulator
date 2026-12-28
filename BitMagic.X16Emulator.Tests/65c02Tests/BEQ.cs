using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class BEQ
{
    [TestMethod]
    public async Task Beq_Jump_Forward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                beq exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e => e.Zero = true)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xf0)
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x816, cycles: 5) // 3 for bne + 2 for lda
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Beq_Jump_Forward_Far()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $8a0
                .org $8a0
                beq exit
                stp
                .org $900
            .exit:
                lda #$10
                stp")
            .Setup(e => e.Zero = true)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x8a0, 0xf0)
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x903, cycles: 9) // 3 for bne + 2 for lda + 1 page change, + 3 for jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Beq_NoJump()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                beq exit
                stp
            .exit:
                lda #$ff
                stp")
            .Setup(e => e.Zero = false)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xf0)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Beq_Jump_Backward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp test
            .exit:
                lda #$10
                stp
            .test:
                beq exit
                stp")
            .Setup(e => e.Zero = true)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x816, 0xf0)
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x816, cycles: 8) // 3 for bne + 2 for lda + 3 for jmp
            .AssertNoOtherChangesExceptIo();
    }
}