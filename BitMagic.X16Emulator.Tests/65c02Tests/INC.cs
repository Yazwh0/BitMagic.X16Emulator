using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class INC
{
    [TestMethod]
    public async Task A()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inc
                stp")
            .Setup(e => e.A = 2)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x1a)
            .Is(Registers.A, 0x03)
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
                inc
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
            .Is(Registers.A, 0x03)
            .Flags(CpuFlags.Overflow, CpuFlags.Carry, CpuFlags.InterruptDisable, CpuFlags.Decimal)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task A_ToZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inc
                stp")
            .Setup(e => e.A = 0xff)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x1a)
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
                inc
                stp")
            .Setup(e => e.A = 0xa0)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x1a)
            .Is(Registers.A, 0xa1)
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
                inc $1234
                stp")
            .Setup(e => e.Memory[0x1234] = 0x02)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xee, 0x34, 0x12])
            .Is(MemoryAreas.Ram, 0x1234, 0x03)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_RomToRam()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $c000")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0x02;

                e.RomBank[0x0000] = 0xee;
                e.RomBank[0x0001] = 0x34;
                e.RomBank[0x0002] = 0x12;
                e.RomBank[0x0003] = 0xdb;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x1234, 0x03)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0xc004)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_RomToBRam()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $c000")
            .Setup(e =>
            {
                e.RamBank[0x0234] = 0x02;

                e.RomBank[0x0000] = 0xee;
                e.RomBank[0x0001] = 0x34;
                e.RomBank[0x0002] = 0xa2;
                e.RomBank[0x0003] = 0xdb;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.BankedRam, 0x00a234, 0x03)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0xc004)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_PreserveFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inc $1234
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
                inc $1234
                stp")
            .Setup(e => e.Memory[0x1234] = 0xff)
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
                inc $1234
                stp")
            .Setup(e => e.Memory[0x1234] = 0xa0)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x1234, 0xa1)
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
                inc $1230, x
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0x02;
                e.X = 4;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xfe, 0x30, 0x12])
            .Is(MemoryAreas.Ram, 0x1234, 0x03)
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
                inc $1230, x
                stp")
            .Setup(e =>
            {
                e.A = 2;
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
                inc $1230, x
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0xff;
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
                inc $1230, x
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0xa0;
                e.X = 4;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x1234, 0xa1)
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
                inc $12
                stp")
            .Setup(e => e.Memory[0x12] = 0x02)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xe6, 0x12])
            .Is(MemoryAreas.Ram, 0x12, 0x03)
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
                inc $12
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
                inc $12
                stp")
            .Setup(e => e.Memory[0x12] = 0xff)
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
                inc $12
                stp")
            .Setup(e => e.Memory[0x12] = 0xa0)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x12, 0xa1)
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
                inc $10,x
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0x02;
                e.X = 0x02;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xf6, 0x10])
            .Is(MemoryAreas.Ram, 0x12, 0x03)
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
                inc $10,x
                stp")
            .Setup(e =>
            {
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
                inc $10,x
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0xff;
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
                inc $10,x
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0xa0;
                e.X = 0x02;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x12, 0xa1)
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
                inc $c000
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
                inc $c000, x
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
