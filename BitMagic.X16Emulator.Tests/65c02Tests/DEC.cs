using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class DEC
{
    [TestMethod]
    public async Task A()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dec
                stp")
            .Setup(e => e.A = 2)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x3a)
            .Is(Registers.A, 0x01)
            .Flags()
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task A_PreserveFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dec
                stp")
            .Setup(e =>
            {
                e.A = 2;
                e.InterruptDisable = true;
                e.Carry = true;
                e.Overflow = true;
                e.Decimal = true;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x01)
            .Flags(CpuFlags.Overflow, CpuFlags.Carry, CpuFlags.InterruptDisable, CpuFlags.Decimal)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task A_ToZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dec
                stp")
            .Setup(e => e.A = 1)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x3a)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task A_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dec
                stp")
            .Setup(e => e.A = 0xa0)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x3a)
            .Is(Registers.A, 0x9f)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task A_ToNegative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dec
                stp")
            .Setup(e => e.A = 0)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x3a)
            .Is(Registers.A, 0xff)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }


    [TestMethod]
    public async Task Abs()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dec $1234
                stp")
            .Setup(e => e.Memory[0x1234] = 0x02)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xce, 0x34, 0x12])
            .Is(MemoryAreas.Ram, 0x1234, 0x01)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_PreserveFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dec $1234
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0x02;
                e.InterruptDisable = true;
                e.Carry = true;
                e.Overflow = true;
                e.Decimal = true;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x1234, 0x01)
            .Flags(CpuFlags.Overflow, CpuFlags.Carry, CpuFlags.InterruptDisable, CpuFlags.Decimal)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_ToZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dec $1234
                stp")
            .Setup(e => e.Memory[0x1234] = 0x01)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x1234, 0x00)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x814, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dec $1234
                stp")
            .Setup(e => e.Memory[0x1234] = 0x00)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x1234, 0xff)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x814, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dec $1230, x
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0x02;
                e.X = 4;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xde, 0x30, 0x12])
            .Is(MemoryAreas.Ram, 0x1234, 0x01)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 7)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_PreserveFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dec $1230, x
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0x02;
                e.X = 4;
                e.InterruptDisable = true;
                e.Carry = true;
                e.Overflow = true;
                e.Decimal = true;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x1234, 0x01)
            .Flags(CpuFlags.Overflow, CpuFlags.Carry, CpuFlags.InterruptDisable, CpuFlags.Decimal)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_ToZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dec $1230, x
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0x01;
                e.X = 4;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x1234, 0x00)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x814, cycles: 7)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dec $1230, x
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0x00;
                e.X = 4;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x1234, 0xff)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x814, cycles: 7)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dec $12
                stp")
            .Setup(e => e.Memory[0x12] = 0x02)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xc6, 0x12])
            .Is(MemoryAreas.Ram, 0x12, 0x01)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_PreserveFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dec $12
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0x02;
                e.InterruptDisable = true;
                e.Carry = true;
                e.Overflow = true;
                e.Decimal = true;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x0012, 0x01)
            .Flags(CpuFlags.Overflow, CpuFlags.Carry, CpuFlags.InterruptDisable, CpuFlags.Decimal)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_ToZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dec $12
                stp")
            .Setup(e => e.Memory[0x12] = 0x01)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x12, 0x00)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dec $12
                stp")
            .Setup(e => e.Memory[0x12] = 0x00)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x12, 0xff)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dec $10,x
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0x02;
                e.X = 0x02;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xd6, 0x10])
            .Is(MemoryAreas.Ram, 0x12, 0x01)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX_PreserveFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dec $10,x
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0x02;
                e.X = 0x02;
                e.InterruptDisable = true;
                e.Carry = true;
                e.Overflow = true;
                e.Decimal = true;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x0012, 0x01)
            .Flags(CpuFlags.Overflow, CpuFlags.Carry, CpuFlags.InterruptDisable, CpuFlags.Decimal)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX_ToZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dec $10,x
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0x01;
                e.X = 0x02;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x12, 0x00)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dec $10,x
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0x00;
                e.X = 0x02;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x12, 0xff)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ReadOnly_Abs()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dec $c000
                stp")
            .Setup(e => e.RomBank[0x0000] = 0x10)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x10, emulator.RomBank[0x0000]);
    }

    [TestMethod]
    public async Task ReadOnly_AbsX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dec $c000, x
                stp")
            .Setup(e =>
            {
                e.RomBank[0x0002] = 0x10;
                e.X = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x10, emulator.RomBank[0x0002]);
    }
}
