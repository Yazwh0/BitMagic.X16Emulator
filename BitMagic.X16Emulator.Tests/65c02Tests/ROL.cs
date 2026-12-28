using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class ROL
{
    [TestMethod]
    public async Task A()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rol
                stp")
            .Setup(e => e.A = 0b00000010)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x2a)
            .Is(Registers.A, 0b00000100)
            .Flags()
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task A_CarrySet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rol
                stp")
            .Setup(e =>
            {
                e.A = 0b00000010;
                e.Carry = true;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x2a)
            .Is(Registers.A, 0b00000101)
            .Flags()
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task A_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rol
                stp")
            .Setup(e =>
            {
                e.A = 0b00000000;
                e.Carry = false;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x2a)
            .Is(Registers.A, 0b00000000)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task A_NotZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rol
                stp")
            .Setup(e =>
            {
                e.A = 0b00000000;
                e.Carry = true;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x2a)
            .Is(Registers.A, 0b00000001)
            .Flags()
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task A_SetCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rol
                stp")
            .Setup(e =>
            {
                e.A = 0b10000010;
                e.Carry = false;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x2a)
            .Is(Registers.A, 0b00000100)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rol $1234
                stp")
            .Setup(e => e.Memory[0x1234] = 0b00000010)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x2e)
            .Is(MemoryAreas.Ram, 0x1234, 0b00000100)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_CarrySet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rol $1234
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0b00000010;
                e.Carry = true;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x2e)
            .Is(MemoryAreas.Ram, 0x1234, 0b00000101)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_SetCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rol $1234
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0b10000010;
                e.Carry = false;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x2e)
            .Is(MemoryAreas.Ram, 0x1234, 0b00000100)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rol $1234
                stp")
            .Setup(e => e.Memory[0x1234] = 0b00000000)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x2e)
            .Is(MemoryAreas.Ram, 0x1234, 0b00000000)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x814, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rol $1200, x
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0b00000010;
                e.X = 0x34;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x3e)
            .Is(MemoryAreas.Ram, 0x1234, 0b00000100)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_PageChange()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rol $12ff, x
                stp")
            .Setup(e =>
            {
                e.Memory[0x1310] = 0b00000010;
                e.X = 0x11;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x3e)
            .Is(MemoryAreas.Ram, 0x1310, 0b00000100)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 7)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_CarrySet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rol $1200, x
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0b00000010;
                e.Carry = true;
                e.X = 0x34;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x3e)
            .Is(MemoryAreas.Ram, 0x1234, 0b00000101)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_SetCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rol $1200, x
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0b10000010;
                e.Carry = false;
                e.X = 0x34;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x3e)
            .Is(MemoryAreas.Ram, 0x1234, 0b00000100)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rol $12
                stp")
            .Setup(e => e.Memory[0x12] = 0b00000010)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x26)
            .Is(MemoryAreas.Ram, 0x12, 0b00000100)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_NotZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rol $12
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b00000000;
                e.Carry = true;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x26)
            .Is(MemoryAreas.Ram, 0x12, 0b00000001)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_CarrySet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rol $12
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b00000010;
                e.Carry = true;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x26)
            .Is(MemoryAreas.Ram, 0x12, 0b00000101)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }


    [TestMethod]
    public async Task Zp_CarrySetZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rol $12
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b00000010;
                e.Carry = true;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x26)
            .Is(MemoryAreas.Ram, 0x12, 0b00000101)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_SetCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rol $12
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b10000010;
                e.Carry = false;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x26)
            .Is(MemoryAreas.Ram, 0x12, 0b00000100)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }


    [TestMethod]
    public async Task ZpX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rol $10, x
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b00000010;
                e.X = 0x02;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x36)
            .Is(MemoryAreas.Ram, 0x12, 0b00000100)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX_CarrySet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rol $10, x
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b00000010;
                e.Carry = true;
                e.X = 0x02;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x36)
            .Is(MemoryAreas.Ram, 0x12, 0b00000101)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX_SetCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rol $10, x
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b10000010;
                e.Carry = false;
                e.X = 0x02;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x36)
            .Is(MemoryAreas.Ram, 0x12, 0b00000100)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX_Wrap()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rol $a0, x
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b10000010;
                e.Carry = false;
                e.X = 0x72;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x36)
            .Is(MemoryAreas.Ram, 0x12, 0b00000100)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Readonly_Abs()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rol $c000
                stp")
            .Setup(e => e.RomBank[0x0000] = 0b00000010)
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Flags()
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual(0b00000010, emulator.RomBank[0x0000]);
    }

    [TestMethod]
    public async Task Readonly_AbsSet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rol $c000
                stp")
            .Setup(e => e.RomBank[0x0000] = 0b10000001)
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Flags(CpuFlags.Carry)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual(0b10000001, emulator.RomBank[0x0000]);
    }

    [TestMethod]
    public async Task Readonly_AbsX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rol $c000, x
                stp")
            .Setup(e =>
            {
                e.RomBank[0x0002] = 0b00000010;
                e.X = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Flags()
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual(0b00000010, emulator.RomBank[0x0002]);
    }

    [TestMethod]
    public async Task Readonly_AbsXSet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rol $c000, x
                stp")
            .Setup(e =>
            {
                e.RomBank[0x0002] = 0b10000001;
                e.X = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Flags(CpuFlags.Carry)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual(0b10000001, emulator.RomBank[0x0002]);
    }
}