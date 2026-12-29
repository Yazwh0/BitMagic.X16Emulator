using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class TAY
{
    [TestMethod]
    public async Task Tay()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tay
                stp")
            .Setup(e => e.A = 2)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xa8)
            .Is(Registers.A, 0x02)
            .Is(Registers.Y, 0x02)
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
                tay
                stp")
            .Setup(e =>
            {
                e.A = 2;
                e.InterruptDisable = true;
                e.Carry = true;
                e.Decimal = true;
                e.Overflow = true;
            })
            .Run();

        run.Compare()
            .Is(Registers.Y, 0x02)
            .Flags(CpuFlags.Overflow, CpuFlags.Carry, CpuFlags.InterruptDisable, CpuFlags.Decimal)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Tay_ToZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tay
                stp")
            .Setup(e =>
            {
                e.Y = 1;
                e.A = 0;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xa8)
            .Is(Registers.A, 0x00)
            .Is(Registers.Y, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Tay_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tay
                stp")
            .Setup(e => e.A = 0xa0)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xa8)
            .Is(Registers.A, 0xa0)
            .Is(Registers.Y, 0xa0)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }
}
