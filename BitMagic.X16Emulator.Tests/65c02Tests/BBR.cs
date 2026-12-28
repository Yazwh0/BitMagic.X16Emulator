using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class BBR
{
    [TestMethod]
    public async Task BBR0_Jump_Forward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbr0 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b11111110;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x0f, 0x10, 0x01])
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x817, cycles: 8) // 5 for bbr + 1 for taken + 2 for lda
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR0_No_Jump()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbr0 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 5) // 5 for bbr
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR0_Jump_Far()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $8a0
                .org $8a0
                bbr0 $10, exit
                stp
                .org $900
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b11111110;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x903, cycles: 6+2+1+3) // 6 for bbr + 2 lda + 1 page change + 3 jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR0_Jump_Backward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp test
            .exit:
                lda #$10
                stp
            .test:
                bbr0 $10, exit
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b11111110;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x816, cycles: 6 + 2 + 3) // 6 for bne + 2 for lda + 3 for jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR1_Jump_Forward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbr1 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b11111101;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x1f, 0x10, 0x01])
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x817, cycles: 8) // 5 for bbr + 1 for taken + 2 for lda
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR1_No_Jump()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbr1 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 5) // 5 for bbr
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR1_Jump_Far()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $8a0
                .org $8a0
                bbr1 $10, exit
                stp
                .org $900
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b11111101;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x903, cycles: 6 + 2 + 1 + 3) // 6 for bbr + 2 lda + 1 page change + 3 jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR1_Jump_Backward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp test
            .exit:
                lda #$10
                stp
            .test:
                bbr1 $10, exit
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b11111101;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x816, cycles: 6 + 2 + 3) // 6 for bne + 2 for lda + 3 for jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR2_Jump_Forward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbr2 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b11111011;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x2f, 0x10, 0x01])
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x817, cycles: 8) // 5 for bbr + 1 for taken + 2 for lda
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR2_No_Jump()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbr2 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 5) // 5 for bbr
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR2_Jump_Far()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $8a0
                .org $8a0
                bbr2 $10, exit
                stp
                .org $900
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b11111011;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x903, cycles: 6 + 2 + 1 + 3) // 6 for bbr + 2 lda + 1 page change + 3 jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR2_Jump_Backward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp test
            .exit:
                lda #$10
                stp
            .test:
                bbr2 $10, exit
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b11111011;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x816, cycles: 6 + 2 + 3) // 6 for bne + 2 for lda + 3 for jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR3_Jump_Forward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbr3 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b11110111;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x3f, 0x10, 0x01])
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x817, cycles: 8) // 5 for bbr + 1 for taken + 2 for lda
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR3_No_Jump()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbr3 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 5) // 5 for bbr
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR3_Jump_Far()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $8a0
                .org $8a0
                bbr3 $10, exit
                stp
                .org $900
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b11110111;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x903, cycles: 6 + 2 + 1 + 3) // 6 for bbr + 2 lda + 1 page change + 3 jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR3_Jump_Backward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp test
            .exit:
                lda #$10
                stp
            .test:
                bbr3 $10, exit
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b11110111;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x816, cycles: 6 + 2 + 3) // 6 for bne + 2 for lda + 3 for jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR4_Jump_Forward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbr4 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b11101111;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x4f, 0x10, 0x01])
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x817, cycles: 8) // 5 for bbr + 1 for taken + 2 for lda
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR4_No_Jump()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbr4 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 5) // 5 for bbr
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR4_Jump_Far()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $8a0
                .org $8a0
                bbr4 $10, exit
                stp
                .org $900
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b11101111;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x903, cycles: 6 + 2 + 1 + 3) // 6 for bbr + 2 lda + 1 page change + 3 jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR4_Jump_Backward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp test
            .exit:
                lda #$10
                stp
            .test:
                bbr4 $10, exit
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b11101111;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x816, cycles: 6 + 2 + 3) // 6 for bne + 2 for lda + 3 for jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR5_Jump_Forward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbr5 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b11011111;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x5f, 0x10, 0x01])
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x817, cycles: 8) // 5 for bbr + 1 for taken + 2 for lda
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR5_No_Jump()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbr5 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 5) // 5 for bbr
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR5_Jump_Far()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $8a0
                .org $8a0
                bbr5 $10, exit
                stp
                .org $900
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b11011111;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x903, cycles: 6 + 2 + 1 + 3) // 6 for bbr + 2 lda + 1 page change + 3 jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR5_Jump_Backward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp test
            .exit:
                lda #$10
                stp
            .test:
                bbr5 $10, exit
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b11011111;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x816, cycles: 6 + 2 + 3) // 6 for bne + 2 for lda + 3 for jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR6_Jump_Forward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbr6 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b10111111;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x6f, 0x10, 0x01])
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x817, cycles: 8) // 5 for bbr + 1 for taken + 2 for lda
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR6_No_Jump()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbr6 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 5) // 5 for bbr
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR6_Jump_Far()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $8a0
                .org $8a0
                bbr6 $10, exit
                stp
                .org $900
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b10111111;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x903, cycles: 6 + 2 + 1 + 3) // 6 for bbr + 2 lda + 1 page change + 3 jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR6_Jump_Backward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp test
            .exit:
                lda #$10
                stp
            .test:
                bbr6 $10, exit
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b10111111;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x816, cycles: 6 + 2 + 3) // 6 for bne + 2 for lda + 3 for jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR7_Jump_Forward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbr7 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b01111111;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x7f, 0x10, 0x01])
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x817, cycles: 8) // 5 for bbr + 1 for taken + 2 for lda
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR7_No_Jump()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bbr7 $10, exit
                stp
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 5) // 5 for bbr
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR7_Jump_Far()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $8a0
                .org $8a0
                bbr7 $10, exit
                stp
                .org $900
            .exit:
                lda #$10
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b01111111;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x903, cycles: 6 + 2 + 1 + 3) // 6 for bbr + 2 lda + 1 page change + 3 jmp
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task BBR7_Jump_Backward()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp test
            .exit:
                lda #$10
                stp
            .test:
                bbr7 $10, exit
                stp")
            .Setup(e =>
            {
                e.Carry = false;
                e.Memory[0x10] = 0b01111111;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags()
            .StoppedAt(0x816, cycles: 6 + 2 + 3) // 6 for bne + 2 for lda + 3 for jmp
            .AssertNoOtherChangesExceptIo();
    }
}