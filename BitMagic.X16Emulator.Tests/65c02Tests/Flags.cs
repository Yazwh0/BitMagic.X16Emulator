using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class Flags
{
    [TestMethod]
    public async Task Sec()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sec
                stp").Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x38)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Clc()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                clc
                stp")
            .Setup(e => e.Carry = true)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x18)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Sed()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sed
                stp").Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xf8)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Decimal)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Cld()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cld
                stp")
            .Setup(e => e.Decimal = true)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xd8)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Sei()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sei
                stp").Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x78)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.InterruptDisable)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Cli()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cli
                stp")
            .Setup(e => e.InterruptDisable = true)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x58)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Clv()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                clv
                stp")
            .Setup(e => e.Overflow = true)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xb8)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }
}