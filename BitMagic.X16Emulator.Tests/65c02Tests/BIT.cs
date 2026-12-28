using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class BIT
{
    [TestMethod]
    public async Task Imm_NoFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit #$01
                stp")
            .Setup(e => e.A = 0x03)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x89, 0x01])
            .Is(Registers.A, 0x03)
            .Flags()
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_Ignore_Accumulator()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit #$00
                stp")
            .Setup(e => e.A = 0x00)
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_Ignore_Accumulator_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit #$80
                stp")
            .Setup(e => e.A = 0x00)
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_Ignore_Accumulator_Overflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit #$40
                stp")
            .Setup(e => e.A = 0x00)
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_Ignore_Accumulator_OverflowNegative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit #$c0
                stp")
            .Setup(e => e.A = 0x00)
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit #$01
                stp")
            .Setup(e => e.A = 0x02)
            .Run();

        run.Compare()
            .Flags(CpuFlags.Zero)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_Zero_PreserveCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit #$01
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Carry = true;
            })
            .Run();

        run.Compare()
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit #$81
                stp")
            .Setup(e => e.A = 0x82)
            .Run();

        run.Compare()
            .Flags()
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_Overflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit #$41
                stp")
            .Setup(e => e.A = 0x42)
            .Run();

        run.Compare()
            .Flags()
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_FlagPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit #$01
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Decimal = true;
                e.Carry = true;
                e.InterruptDisable = true;
            })
            .Run();

        run.Compare()
            .Flags(CpuFlags.Carry, CpuFlags.InterruptDisable, CpuFlags.Decimal)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_NoFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Memory[0x1234] = 0x01;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x2c, 0x34, 0x12])
            .Is(Registers.A, 0x03)
            .Flags()
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x1234] = 0x01;
            })
            .Run();

        run.Compare()
            .Flags(CpuFlags.Zero)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x82;
                e.Memory[0x1234] = 0x81;
            })
            .Run();

        run.Compare()
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Overflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x42;
                e.Memory[0x1234] = 0x41;
            })
            .Run();

        run.Compare()
            .Flags(CpuFlags.Overflow)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_OverflowAndZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x20;
                e.Memory[0x1234] = 0x40;
            })
            .Run();

        run.Compare()
            .Flags(CpuFlags.Zero, CpuFlags.Overflow)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_FlagPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Decimal = true;
                e.Carry = true;
                e.InterruptDisable = true;
                e.Memory[0x1234] = 0x01;
            })
            .Run();

        run.Compare()
            .Flags(CpuFlags.Carry, CpuFlags.InterruptDisable, CpuFlags.Decimal)
            .AssertNoOtherChangesExceptIo();
    }


    [TestMethod]
    public async Task Abs_FromRom()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $c000
                ")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x1234] = 0x01;
                e.RomBank[0x0000] = 0x2c;
                e.RomBank[0x0001] = 0x34;
                e.RomBank[0x0002] = 0x12;
                e.RomBank[0x0003] = 0xdb;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x02)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0xc004)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_NoFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $1230, x
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Memory[0x1234] = 0x01;
                e.X = 0x04;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x3c, 0x30, 0x12])
            .Is(Registers.A, 0x03)
            .Flags()
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $1230, x
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x1234] = 0x01;
                e.X = 0x04;
            })
            .Run();

        run.Compare()
            .Flags(CpuFlags.Zero)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $1230, x
                stp")
            .Setup(e =>
            {
                e.A = 0x82;
                e.Memory[0x1234] = 0x81;
                e.X = 0x04;
            })
            .Run();

        run.Compare()
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_Overflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $1230, x
                stp")
            .Setup(e =>
            {
                e.A = 0x42;
                e.Memory[0x1234] = 0x41;
                e.X = 0x04;
            })
            .Run();

        run.Compare()
            .Flags(CpuFlags.Overflow)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_FlagPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $1230, x
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Decimal = true;
                e.Carry = true;
                e.InterruptDisable = true;
                e.Memory[0x1234] = 0x01;
                e.X = 0x04;
            })
            .Run();

        run.Compare()
            .Flags(CpuFlags.Carry, CpuFlags.InterruptDisable, CpuFlags.Decimal)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_NoFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $12
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Memory[0x12] = 0x01;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x24, 0x12])
            .Is(Registers.A, 0x03)
            .Flags()
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $12
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x12] = 0x01;
            })
            .Run();

        run.Compare()
            .Flags(CpuFlags.Zero)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $12
                stp")
            .Setup(e =>
            {
                e.A = 0x82;
                e.Memory[0x12] = 0x81;
            })
            .Run();

        run.Compare()
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_Overflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $12
                stp")
            .Setup(e =>
            {
                e.A = 0x42;
                e.Memory[0x12] = 0x41;
            })
            .Run();

        run.Compare()
            .Flags(CpuFlags.Overflow)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_FlagPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $12
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Decimal = true;
                e.Carry = true;
                e.InterruptDisable = true;
                e.Memory[0x12] = 0x01;
            })
            .Run();

        run.Compare()
            .Flags(CpuFlags.Carry, CpuFlags.InterruptDisable, CpuFlags.Decimal)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX_NoFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $10, x
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Memory[0x12] = 0x01;
                e.X = 2;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x34, 0x10])
            .Is(Registers.A, 0x03)
            .Flags()
            .StoppedAt(0x813, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $10, x
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x12] = 0x01;
                e.X = 2;
            })
            .Run();

        run.Compare()
            .Flags(CpuFlags.Zero)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $10, x
                stp")
            .Setup(e =>
            {
                e.A = 0x82;
                e.Memory[0x12] = 0x81;
                e.X = 2;
            })
            .Run();

        run.Compare()
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX_Overflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $10, x
                stp")
            .Setup(e =>
            {
                e.A = 0x42;
                e.Memory[0x12] = 0x41;
                e.X = 2;
            })
            .Run();

        run.Compare()
            .Flags(CpuFlags.Overflow)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX_FlagPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $10, x
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Decimal = true;
                e.Carry = true;
                e.InterruptDisable = true;
                e.Memory[0x12] = 0x01;
                e.X = 2;
            })
            .Run();

        run.Compare()
            .Flags(CpuFlags.Carry, CpuFlags.InterruptDisable, CpuFlags.Decimal)
            .AssertNoOtherChangesExceptIo();
    }
}