using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class ASL
{
    [TestMethod]
    public async Task A()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl
                stp")
            .Setup(e => e.A = 0b00000010)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x0a)
            .Is(Registers.A, 0b00000100)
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
                asl
                stp")
            .Setup(e => e.A = 0b10000000)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x0a)
            .Is(Registers.A, 0b00000000)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task A_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl
                stp")
            .Setup(e => e.A = 0b01000000)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x0a)
            .Is(Registers.A, 0b10000000)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task A_CarrySet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl
                stp")
            .Setup(e =>
            {
                e.A = 0b00000010;
                e.Carry = true;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x0a)
            .Is(Registers.A, 0b00000100)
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
                asl
                stp")
            .Setup(e =>
            {
                e.A = 0b10000010;
                e.Carry = false;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x0a)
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
                asl $1234
                stp")
            .Setup(e => e.Memory[0x1234] = 0b00000010)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x0e)
            .Is(MemoryAreas.Ram, 0x1234, 0b00000100)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl $1234
                stp")
            .Setup(e => e.Memory[0x1234] = 0b01000000)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x0e)
            .Is(MemoryAreas.Ram, 0x1234, 0b10000000)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x814, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Clear()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl $1234
                stp")
            .Setup(e => e.Memory[0x1234] = 0b10000000)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x0e)
            .Is(MemoryAreas.Ram, 0x1234, 0b00000000)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_AllClear()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl $1234
                stp")
            .Setup(e => e.Memory[0x1234] = 0b00000000)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x0e)
            .Is(MemoryAreas.Ram, 0x1234, 0b00000000)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x814, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_CarrySet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl $1234
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0b00000010;
                e.Carry = true;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x0e)
            .Is(MemoryAreas.Ram, 0x1234, 0b00000100)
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
                asl $1234
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0b10000010;
                e.Carry = false;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x0e)
            .Is(MemoryAreas.Ram, 0x1234, 0b00000100)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl $1230, X
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0b00000010;
                e.X = 4;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x1e)
            .Is(MemoryAreas.Ram, 0x1234, 0b00000100)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_CarrySet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl $1230, X
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0b00000010;
                e.Carry = true;
                e.X = 4;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x1e)
            .Is(MemoryAreas.Ram, 0x1234, 0b00000100)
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
                asl $1230, X
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0b10000010;
                e.Carry = false;
                e.X = 4;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x1e)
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
                asl $12
                stp")
            .Setup(e => e.Memory[0x12] = 0b00000010)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x06)
            .Is(MemoryAreas.Ram, 0x12, 0b00000100)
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
                asl $12
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b00000010;
                e.Carry = true;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x06)
            .Is(MemoryAreas.Ram, 0x12, 0b00000100)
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
                asl $12
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b10000010;
                e.Carry = false;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x06)
            .Is(MemoryAreas.Ram, 0x12, 0b00000100)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zpx()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl $10, X
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b00000010;
                e.X = 2;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x16)
            .Is(MemoryAreas.Ram, 0x12, 0b00000100)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zpx_Wrap()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl $a0, X
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b00000010;
                e.X = 0x72;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x16)
            .Is(MemoryAreas.Ram, 0x12, 0b00000100)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zpx_CarrySet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl $10, X
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b00000010;
                e.Carry = true;
                e.X = 2;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x16)
            .Is(MemoryAreas.Ram, 0x12, 0b00000100)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zpx_SetCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl $10, X
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b10000010;
                e.Carry = false;
                e.X = 2;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x16)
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
                asl $c000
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
                asl $c000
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
                asl $c000, x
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
                asl $c000, x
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