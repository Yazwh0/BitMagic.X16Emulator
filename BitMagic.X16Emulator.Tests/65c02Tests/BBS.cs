using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class BBS
{
    [TestMethod]
    public async Task BBS0_Jump_Forward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbs0 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b00000001;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x8f, 0x10, 0x01])
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x817, cycles: 8) // 5 for bbs + 1 for taken + 2 for lda
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS0_No_Jump()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbs0 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0x00;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 5) // 5 for bbs
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS0_Jump_Far()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $8a0
                .org $8a0
                bbs0 $10, exit
                stp
                .org $900
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b00000001;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x903, cycles: 6 + 2 + 1 + 3) // 6 for bbs + 2 lda + 1 page change + 3 jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS0_Jump_Backward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp test
            .exit:
                lda #$10
                stp
            .test:
                bbs0 $10, exit
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b00000001;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x816, cycles: 6 + 2 + 3) // 6 for bne + 2 for lda + 3 for jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS1_Jump_Forward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbs1 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b00000010;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x9f, 0x10, 0x01])
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x817, cycles: 8) // 5 for bbs + 1 for taken + 2 for lda
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS1_No_Jump()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbs1 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0x00;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 5) // 5 for bbs
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS1_Jump_Far()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $8a0
                .org $8a0
                bbs1 $10, exit
                stp
                .org $900
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b00000010;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x903, cycles: 6 + 2 + 1 + 3) // 6 for bbs + 2 lda + 1 page change + 3 jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS1_Jump_Backward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp test
            .exit:
                lda #$10
                stp
            .test:
                bbs1 $10, exit
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b00000010;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x816, cycles: 6 + 2 + 3) // 6 for bne + 2 for lda + 3 for jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS2_Jump_Forward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbs2 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b00000100;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xaf, 0x10, 0x01])
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x817, cycles: 8) // 5 for bbs + 1 for taken + 2 for lda
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS2_No_Jump()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbs2 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0x00;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 5) // 5 for bbs
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS2_Jump_Far()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $8a0
                .org $8a0
                bbs2 $10, exit
                stp
                .org $900
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b00000100;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x903, cycles: 6 + 2 + 1 + 3) // 6 for bbs + 2 lda + 1 page change + 3 jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS2_Jump_Backward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp test
            .exit:
                lda #$10
                stp
            .test:
                bbs2 $10, exit
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b00000100;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x816, cycles: 6 + 2 + 3) // 6 for bne + 2 for lda + 3 for jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS3_Jump_Forward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbs3 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b00001000;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xbf, 0x10, 0x01])
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x817, cycles: 8) // 5 for bbs + 1 for taken + 2 for lda
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS3_No_Jump()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbs3 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0x00;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 5) // 5 for bbs
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS3_Jump_Far()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $8a0
                .org $8a0
                bbs3 $10, exit
                stp
                .org $900
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b00001000;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x903, cycles: 6 + 2 + 1 + 3) // 6 for bbs + 2 lda + 1 page change + 3 jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS3_Jump_Backward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp test
            .exit:
                lda #$10
                stp
            .test:
                bbs3 $10, exit
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b00001000;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x816, cycles: 6 + 2 + 3) // 6 for bne + 2 for lda + 3 for jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS4_Jump_Forward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbs4 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b00010000;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xcf, 0x10, 0x01])
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x817, cycles: 8) // 5 for bbs + 1 for taken + 2 for lda
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS4_No_Jump()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbs4 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0x00;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 5) // 5 for bbs
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS4_Jump_Far()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $8a0
                .org $8a0
                bbs4 $10, exit
                stp
                .org $900
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b00010000;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x903, cycles: 6 + 2 + 1 + 3) // 6 for bbs + 2 lda + 1 page change + 3 jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS4_Jump_Backward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp test
            .exit:
                lda #$10
                stp
            .test:
                bbs4 $10, exit
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b00010000;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x816, cycles: 6 + 2 + 3) // 6 for bne + 2 for lda + 3 for jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS5_Jump_Forward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbs5 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b00100000;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xdf, 0x10, 0x01])
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x817, cycles: 8) // 5 for bbs + 1 for taken + 2 for lda
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS5_No_Jump()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbs5 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0x00;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 5) // 5 for bbs
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS5_Jump_Far()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $8a0
                .org $8a0
                bbs5 $10, exit
                stp
                .org $900
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b00100000;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x903, cycles: 6 + 2 + 1 + 3) // 6 for bbs + 2 lda + 1 page change + 3 jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS5_Jump_Backward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp test
            .exit:
                lda #$10
                stp
            .test:
                bbs5 $10, exit
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b00100000;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x816, cycles: 6 + 2 + 3) // 6 for bne + 2 for lda + 3 for jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS6_Jump_Forward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbs6 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b01000000;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xef, 0x10, 0x01])
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x817, cycles: 8) // 5 for bbs + 1 for taken + 2 for lda
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS6_No_Jump()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbs6 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0x00;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 5) // 5 for bbs
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS6_Jump_Far()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $8a0
                .org $8a0
                bbs6 $10, exit
                stp
                .org $900
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b01000000;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x903, cycles: 6 + 2 + 1 + 3) // 6 for bbs + 2 lda + 1 page change + 3 jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS6_Jump_Backward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp test
            .exit:
                lda #$10
                stp
            .test:
                bbs6 $10, exit
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b01000000;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x816, cycles: 6 + 2 + 3) // 6 for bne + 2 for lda + 3 for jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS7_Jump_Forward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbs7 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b10000000;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xff, 0x10, 0x01])
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x817, cycles: 8) // 5 for bbs + 1 for taken + 2 for lda
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS7_No_Jump()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbs7 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0x00;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 5) // 5 for bbs
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS7_Jump_Far()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $8a0
                .org $8a0
                bbs7 $10, exit
                stp
                .org $900
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b10000000;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x903, cycles: 6 + 2 + 1 + 3) // 6 for bbs + 2 lda + 1 page change + 3 jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBS7_Jump_Backward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp test
            .exit:
                lda #$10
                stp
            .test:
                bbs7 $10, exit
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b10000000;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x816, cycles: 6 + 2 + 3) // 6 for bne + 2 for lda + 3 for jmp
            .AssertNoOtherChangesExceptIo();
    }
}