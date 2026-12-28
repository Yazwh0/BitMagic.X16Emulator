using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class DEY
{
    [TestMethod]
    public async Task Dey()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dey
                stp")
            .Setup(e => e.Y = 2)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x88)
            .Is(Registers.A, 0x00)
            .Is(Registers.Y, 0x01)
            .Flags()
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Dey_ToZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dey
                stp")
            .Setup(e => e.Y = 1)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x88)
            .Is(Registers.A, 0x00)
            .Is(Registers.Y, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Dey_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dey
                stp")
            .Setup(e => e.Y = 0xa0)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x88)
            .Is(Registers.A, 0x00)
            .Is(Registers.Y, 0x9f)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Dey_ToNegative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dey
                stp")
            .Setup(e => e.Y = 0)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x88)
            .Is(Registers.A, 0x00)
            .Is(Registers.Y, 0xff)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }
}
