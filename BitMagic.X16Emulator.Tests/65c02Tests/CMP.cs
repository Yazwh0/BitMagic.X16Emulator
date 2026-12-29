using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class CMP
{
    [TestMethod]
    public async Task Imm_Equal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp #$10
                stp")
            .Setup(e => e.A = 0x10)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xc9, 0x10])
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_LessThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp #$20
                stp")
            .Setup(e => e.A = 0x10)
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_GreaterThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp #$05
                stp")
            .Setup(e => e.A = 0x10)
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Equal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Memory[0x1234] = 0x10;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xcd, 0x34, 0x12])
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_LessThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Memory[0x1234] = 0x20;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_GreaterThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Memory[0x1234] = 0x05;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_Equal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $1230,x
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.X = 0x04;
                e.Memory[0x1234] = 0x10;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xdd, 0x30, 0x12])
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_EqualPagePentalty()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $11f0,x
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.X = 0x44;
                e.Memory[0x1234] = 0x10;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_LessThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $1230,x
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.X = 0x04;
                e.Memory[0x1234] = 0x20;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_GreaterThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $1230,x
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.X = 0x04;
                e.Memory[0x1234] = 0x05;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsY_Equal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $1230,y
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Y = 0x04;
                e.Memory[0x1234] = 0x10;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xd9, 0x30, 0x12])
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsY_EqualPagePentalty()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $11f0,y
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Y = 0x44;
                e.Memory[0x1234] = 0x10;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsY_LessThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $1230,y
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Y = 0x04;
                e.Memory[0x1234] = 0x20;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsY_GreaterThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $1230,y
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Y = 0x04;
                e.Memory[0x1234] = 0x05;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_Equal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $12
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Memory[0x12] = 0x10;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xc5, 0x12])
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_LessThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $12
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Memory[0x12] = 0x20;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_GreaterThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $12
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Memory[0x12] = 0x05;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX_Equal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $10, x
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Memory[0x12] = 0x10;
                e.X = 0x02;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xd5, 0x10])
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX_LessThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $10, x
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Memory[0x12] = 0x20;
                e.X = 0x02;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x813, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX_GreaterThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $10, x
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.X = 0x02;
                e.Memory[0x12] = 0x05;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Ind_Equal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp ($12)
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Memory[0x1234] = 0x10;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xd2, 0x12])
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Ind_LessThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp ($12)
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Memory[0x1234] = 0x20;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Ind_GreaterThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp ($12)
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Memory[0x1234] = 0x05;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndX_Equal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp ($10,x)
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.X = 0x02;
                e.Memory[0x1234] = 0x10;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xc1, 0x10])
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndX_LessThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp ($10,x)
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.X = 0x02;
                e.Memory[0x1234] = 0x20;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndX_GreaterThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp ($10,x)
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.X = 0x02;
                e.Memory[0x1234] = 0x05;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndY_Equal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp ($12),y
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Y = 0x04;
                e.Memory[0x1234] = 0x10;
                e.Memory[0x12] = 0x30;
                e.Memory[0x13] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xd1, 0x12])
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndY_EqualPagePentalty()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp ($12),y
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Y = 0x44;
                e.Memory[0x1234] = 0x10;
                e.Memory[0x12] = 0xf0;
                e.Memory[0x13] = 0x11;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xd1, 0x12])
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndY_LessThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp ($12),y
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Y = 0x04;
                e.Memory[0x1234] = 0x20;
                e.Memory[0x12] = 0x30;
                e.Memory[0x13] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndY_GreaterThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp ($12),y
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Y = 0x04;
                e.Memory[0x1234] = 0x05;
                e.Memory[0x12] = 0x30;
                e.Memory[0x13] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x10)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }
}