using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class TAX
{
    [TestMethod]
    public async Task Tax()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tax
                stp")
            .Setup(e => e.A = 2)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xaa)
            .Is(Registers.A, 0x02)
            .Is(Registers.X, 0x02)
            .Flags()
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Tax_PreserveFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tax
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
            .Is(Registers.X, 0x02)
            .Flags(CpuFlags.Overflow, CpuFlags.Carry, CpuFlags.InterruptDisable, CpuFlags.Decimal)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Tax_ToZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tax
                stp")
            .Setup(e =>
            {
                e.X = 1;
                e.A = 0;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xaa)
            .Is(Registers.A, 0x00)
            .Is(Registers.X, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Tax_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tax
                stp")
            .Setup(e => e.A = 0xa0)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xaa)
            .Is(Registers.A, 0xa0)
            .Is(Registers.X, 0xa0)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }
}
