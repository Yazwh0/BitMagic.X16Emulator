using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class DEX
{
    [TestMethod]
    public async Task Dex()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dex
                stp")
            .Setup(e => e.X = 2)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xca)
            .Is(Registers.A, 0x00)
            .Is(Registers.X, 0x01)
            .Flags()
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Dex_ToZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dex
                stp")
            .Setup(e => e.X = 1)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xca)
            .Is(Registers.A, 0x00)
            .Is(Registers.X, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Dex_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dex
                stp")
            .Setup(e => e.X = 0xa0)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xca)
            .Is(Registers.A, 0x00)
            .Is(Registers.X, 0x9f)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Dex_ToNegative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dex
                stp")
            .Setup(e => e.X = 0)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xca)
            .Is(Registers.A, 0x00)
            .Is(Registers.X, 0xff)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }
}
