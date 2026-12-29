using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class RMB
{
    [TestMethod]
    public async Task RMB0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rmb0 $10
                stp")
            .Setup(e => e.Memory[0x10] = 0xff)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x07)
            .Is(MemoryAreas.Ram, 0x10, 0b11111110)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task RMB1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rmb1 $10
                stp")
            .Setup(e => e.Memory[0x10] = 0xff)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x17)
            .Is(MemoryAreas.Ram, 0x10, 0b11111101)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task RMB2()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rmb2 $10
                stp")
            .Setup(e => e.Memory[0x10] = 0xff)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x27)
            .Is(MemoryAreas.Ram, 0x10, 0b11111011)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task RMB3()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rmb3 $10
                stp")
            .Setup(e => e.Memory[0x10] = 0xff)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x37)
            .Is(MemoryAreas.Ram, 0x10, 0b11110111)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task RMB4()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rmb4 $10
                stp")
            .Setup(e => e.Memory[0x10] = 0xff)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x47)
            .Is(MemoryAreas.Ram, 0x10, 0b11101111)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task RMB5()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rmb5 $10
                stp")
            .Setup(e => e.Memory[0x10] = 0xff)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x57)
            .Is(MemoryAreas.Ram, 0x10, 0b11011111)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task RMB6()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rmb6 $10
                stp")
            .Setup(e => e.Memory[0x10] = 0xff)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x67)
            .Is(MemoryAreas.Ram, 0x10, 0b10111111)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task RMB7()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                rmb7 $10
                stp")
            .Setup(e => e.Memory[0x10] = 0xff)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x77)
            .Is(MemoryAreas.Ram, 0x10, 0b01111111)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }
}