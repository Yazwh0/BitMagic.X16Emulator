using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class TYA
{
    [TestMethod]
    public async Task Tya()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tya
                stp")
            .Setup(e => e.Y = 2)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x98)
            .Is(Registers.A, 0x02)
            .Flags()
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Tya_PreserveFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tya
                stp")
            .Setup(e =>
            {
                e.Y = 2;
                e.InterruptDisable = true;
                e.Carry = true;
                e.Decimal = true;
                e.Overflow = true;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x02)
            .Flags(CpuFlags.Overflow, CpuFlags.Carry, CpuFlags.InterruptDisable, CpuFlags.Decimal)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Tya_ToZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tya
                stp")
            .Setup(e =>
            {
                e.A = 1;
                e.Y = 0;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x98)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Tya_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tya
                stp")
            .Setup(e => e.Y = 0xa0)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x98)
            .Is(Registers.A, 0xa0)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }
}
