using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class TSB
{
    [TestMethod]
    public async Task Zp()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tsb $10
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x10] = 0x01;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x04, 0x10])
            .Is(MemoryAreas.Ram, 0x10, 0x03)
            .Is(Registers.A, 0x02)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_PreserveFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tsb $10
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x10] = 0x01;

                e.Carry = true;
                e.Negative = true;
                e.InterruptDisable = true;
                e.Overflow = true;
                e.Decimal = true;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x0010, 0x03)
            .Flags(CpuFlags.Zero, CpuFlags.Negative, CpuFlags.Overflow, CpuFlags.Carry, CpuFlags.InterruptDisable, CpuFlags.Decimal)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tsb $10
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.Memory[0x10] = 0x00;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x10, 0x00)
            .Flags(CpuFlags.Zero)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tsb $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x1234] = 0x01;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x0c, 0x34, 0x12])
            .Is(MemoryAreas.Ram, 0x1234, 0x03)
            .Is(Registers.A, 0x02)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x814, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Readonly()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tsb $c000
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.RomBank[0x0000] = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(Registers.A, 0x02)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x814, cycles: 6)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual(0x01, emulator.RomBank[0x0000]);
    }

    [TestMethod]
    public async Task Abs_PreserveFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tsb $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x1234] = 0x03;

                e.Carry = true;
                e.Negative = true;
                e.InterruptDisable = true;
                e.Overflow = true;
                e.Decimal = true;
            })
            .Run();

        run.Compare()
            .Flags(CpuFlags.Negative, CpuFlags.Overflow, CpuFlags.Carry, CpuFlags.InterruptDisable, CpuFlags.Decimal)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tsb $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.Memory[0x1234] = 0x00;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x1234, 0x00)
            .Flags(CpuFlags.Zero)
            .AssertNoOtherChangesExceptIo();
    }
}