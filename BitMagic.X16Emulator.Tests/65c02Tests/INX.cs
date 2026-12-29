using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class INX
{
    [TestMethod]
    public async Task Inx()
    {
        
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inx
                stp")
            .Setup(e => e.X = 2)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xe8)
            .Is(Registers.A, 0x00)
            .Is(Registers.X, 0x03)
            .Flags()
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Inx_PreserveFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inx
                stp")
            .Setup(e =>
            {
                e.X = 2;
                e.InterruptDisable = true;
                e.Carry = true;
                e.Overflow = true;
                e.Decimal = true;
            })
            .Run();

        run.Compare()
            .Is(Registers.X, 0x03)
            .Flags(CpuFlags.Overflow, CpuFlags.Carry, CpuFlags.InterruptDisable, CpuFlags.Decimal)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Inx_ToZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inx
                stp")
            .Setup(e => e.X = 0xff)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xe8)
            .Is(Registers.A, 0x00)
            .Is(Registers.X, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Inx_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inx
                stp")
            .Setup(e => e.X = 0xa0)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xe8)
            .Is(Registers.A, 0x00)
            .Is(Registers.X, 0xa1)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Inx_ToNegative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inx
                stp")
            .Setup(e => e.X = 0x7f)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xe8)
            .Is(Registers.A, 0x00)
            .Is(Registers.X, 0x80)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }
}

