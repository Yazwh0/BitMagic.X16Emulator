using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class ADC
{
    [TestMethod]
    public async Task Imm()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc #$03
                stp")
            .Setup(e => e.A = 0x02)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x69, 0x03])
            .Is(Registers.A, 0x05)
            .Flags()
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_WithCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc #$03
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Carry = true;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x06)
            .Flags()
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_DoNothing()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc #0
                stp")
            .Setup(e =>
            {
                e.A = 0x0;
                e.Carry = false;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_ZeroCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc #$fe
                stp")
            .Setup(e => e.A = 0x02)
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_NegativeOverflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc #$70
                stp")
            .Setup(e => e.A = 0x12)
            .Run();

        run.Compare()
            .Is(Registers.A, 0x82)
            .Flags(CpuFlags.Negative, CpuFlags.Overflow)
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x1234] = 0x03;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x6d, 0x34, 0x12])
            .Is(Registers.A, 0x05)
            .Flags()
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_DoNothing()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.Memory[0x1234] = 0x00;
                e.Carry = false;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_FromRom()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $c000")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x1234] = 0x03;

                e.RomBank[0x0000] = 0x6d;
                e.RomBank[0x0001] = 0x34;
                e.RomBank[0x0002] = 0x12;
                e.RomBank[0x0003] = 0xdb;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x05)
            .Flags()
            .StoppedAt(0xc004)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_WithCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Carry = true;
                e.Memory[0x1234] = 0x03;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x06)
            .Flags()
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_ZeroCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x1234] = 0xfe;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_NegativeOverflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x12;
                e.Memory[0x1234] = 0x70;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x82)
            .Flags(CpuFlags.Negative, CpuFlags.Overflow)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1230, x
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.X = 0x04;
                e.Memory[0x1234] = 0x03;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x7d, 0x30, 0x12])
            .Is(Registers.A, 0x05)
            .Flags()
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_PageChange()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $11f0, x
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.X = 0x44;
                e.Memory[0x1234] = 0x03;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x05)
            .Flags()
            .StoppedAt(0x814, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_WithCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1230, x
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.X = 0x04;
                e.Carry = true;
                e.Memory[0x1234] = 0x03;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x06)
            .Flags()
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_ZeroCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1230, x
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.X = 0x04;
                e.Memory[0x1234] = 0xfe;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_NegativeOverflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1230, x
                stp")
            .Setup(e =>
            {
                e.A = 0x12;
                e.X = 0x04;
                e.Memory[0x1234] = 0x70;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x82)
            .Flags(CpuFlags.Negative, CpuFlags.Overflow)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsY()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1230, y
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Y = 0x04;
                e.Memory[0x1234] = 0x03;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x79, 0x30, 0x12])
            .Is(Registers.A, 0x05)
            .Flags()
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsY_PageChange()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $11f0, y
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Y = 0x44;
                e.Memory[0x1234] = 0x03;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x05)
            .Flags()
            .StoppedAt(0x814, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsY_WithCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1230, y
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Y = 0x04;
                e.Carry = true;
                e.Memory[0x1234] = 0x03;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x06)
            .Flags()
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsY_ZeroCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1230, y
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Y = 0x04;
                e.Memory[0x1234] = 0xfe;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsY_Overflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1230, y
                stp")
            .Setup(e =>
            {
                e.A = 0xfe;
                e.Y = 0x04;
                e.Memory[0x1234] = 0xfe;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xfc)
            .Flags(CpuFlags.Negative, CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsY_NegativeOverflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1230, y
                stp")
            .Setup(e =>
            {
                e.A = 0x12;
                e.Y = 0x04;
                e.Memory[0x1234] = 0x70;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x82)
            .Flags(CpuFlags.Negative, CpuFlags.Overflow)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $12
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x12] = 0x03;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x65, 0x12])
            .Is(Registers.A, 0x05)
            .Flags()
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_WithCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $12
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Carry = true;
                e.Memory[0x12] = 0x03;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x06)
            .Flags()
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_ZeroCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $12
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x12] = 0xfe;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_NegativeOverflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $12
                stp")
            .Setup(e =>
            {
                e.A = 0x12;
                e.Memory[0x12] = 0x70;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x82)
            .Flags(CpuFlags.Negative, CpuFlags.Overflow)
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $10, x
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x12] = 0x03;
                e.X = 2;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x75, 0x10])
            .Is(Registers.A, 0x05)
            .Flags()
            .StoppedAt(0x813, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX_WithCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $10, x
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Carry = true;
                e.Memory[0x12] = 0x03;
                e.X = 2;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x06)
            .Flags()
            .StoppedAt(0x813, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX_ZeroCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $10, x
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x12] = 0xfe;
                e.X = 2;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX_NegativeOverflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $10, x
                stp")
            .Setup(e =>
            {
                e.A = 0x12;
                e.Memory[0x12] = 0x70;
                e.X = 2;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x82)
            .Flags(CpuFlags.Negative, CpuFlags.Overflow)
            .StoppedAt(0x813, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX_Wrap()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $a0, x
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x12] = 0x03;
                e.X = 0x72;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x05)
            .Flags()
            .StoppedAt(0x813, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Ind()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($10)
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x1234] = 0x03;
                e.Memory[0x10] = 0x34;
                e.Memory[0x11] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x72, 0x10])
            .Is(Registers.A, 0x05)
            .Flags()
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Ind_WithCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($10)
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Carry = true;
                e.Memory[0x1234] = 0x03;
                e.Memory[0x10] = 0x34;
                e.Memory[0x11] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x06)
            .Flags()
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Ind_ZeroCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($10)
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x1234] = 0xfe;
                e.Memory[0x10] = 0x34;
                e.Memory[0x11] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Ind_NegativeOverflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($10)
                stp")
            .Setup(e =>
            {
                e.A = 0x12;
                e.Memory[0x1234] = 0x70;
                e.Memory[0x10] = 0x34;
                e.Memory[0x11] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x82)
            .Flags(CpuFlags.Negative, CpuFlags.Overflow)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($0f, x)
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.X = 0x01;
                e.Memory[0x1234] = 0x03;
                e.Memory[0x10] = 0x34;
                e.Memory[0x11] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x61, 0x0f])
            .Is(Registers.A, 0x05)
            .Flags()
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndX_Wrap()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($a0, x)
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x1234] = 0x03;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
                e.X = 0x72;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x05)
            .Flags()
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndX_WithCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($0f, x)
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.X = 0x01;
                e.Carry = true;
                e.Memory[0x1234] = 0x03;
                e.Memory[0x10] = 0x34;
                e.Memory[0x11] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x06)
            .Flags()
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndX_ZeroCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($0f, x)
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.X = 0x01;
                e.Memory[0x1234] = 0xfe;
                e.Memory[0x10] = 0x34;
                e.Memory[0x11] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndX_NegativeOverflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($0f, x)
                stp")
            .Setup(e =>
            {
                e.A = 0x12;
                e.X = 0x01;
                e.Memory[0x1234] = 0x70;
                e.Memory[0x10] = 0x34;
                e.Memory[0x11] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x82)
            .Flags(CpuFlags.Negative, CpuFlags.Overflow)
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }


    [TestMethod]
    public async Task IndY()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($10), y
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Y = 0x04;
                e.Memory[0x1234] = 0x03;
                e.Memory[0x10] = 0x30;
                e.Memory[0x11] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x71, 0x10])
            .Is(Registers.A, 0x05)
            .Flags()
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndY_Page()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($10),y
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x1234] = 0x03;
                e.Memory[0x10] = 0xf0;
                e.Memory[0x11] = 0x11;
                e.Y = 0x44;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x05)
            .Flags()
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndY_WithCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($0f), y
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Y = 0x04;
                e.Carry = true;
                e.Memory[0x1234] = 0x03;
                e.Memory[0x10] = 0x30;
                e.Memory[0x11] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x03)
            .Flags()
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndY_ZeroCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($10), y
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Y = 0x04;
                e.Memory[0x1234] = 0xfe;
                e.Memory[0x10] = 0x30;
                e.Memory[0x11] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndY_NegativeOverflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($10), y
                stp")
            .Setup(e =>
            {
                e.A = 0x12;
                e.Y = 0x04;
                e.Memory[0x1234] = 0x70;
                e.Memory[0x10] = 0x30;
                e.Memory[0x11] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x82)
            .Flags(CpuFlags.Negative, CpuFlags.Overflow)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }
}