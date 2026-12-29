using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class TXA
{
    [TestMethod]
    public async Task Txa()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                txa
                stp")
            .Setup(e => e.X = 2)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x8a)
            .Is(Registers.A, 0x02)
            .Flags()
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Txa_PreserveFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                txa
                stp")
            .Setup(e =>
            {
                e.X = 2;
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
    public async Task Txa_ToZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                txa
                stp")
            .Setup(e =>
            {
                e.A = 1;
                e.X = 0;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x8a)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Txa_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                txa
                stp")
            .Setup(e => e.X = 0xa0)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x8a)
            .Is(Registers.A, 0xa0)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }
}
