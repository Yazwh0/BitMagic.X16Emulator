using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class SMB
{
    [TestMethod]
    public async Task SMB0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                smb0 $10
                stp")
            .Setup(e => e.Memory[0x10] = 0x00)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x87)
            .Is(MemoryAreas.Ram, 0x10, 0b00000001)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task SMB1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                smb1 $10
                stp")
            .Setup(e => e.Memory[0x10] = 0x00)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x97)
            .Is(MemoryAreas.Ram, 0x10, 0b00000010)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task SMB2()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                smb2 $10
                stp")
            .Setup(e => e.Memory[0x10] = 0x00)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xa7)
            .Is(MemoryAreas.Ram, 0x10, 0b00000100)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task SMB3()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                smb3 $10
                stp")
            .Setup(e => e.Memory[0x10] = 0x00)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xb7)
            .Is(MemoryAreas.Ram, 0x10, 0b00001000)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task SMB4()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                smb4 $10
                stp")
            .Setup(e => e.Memory[0x10] = 0x00)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xc7)
            .Is(MemoryAreas.Ram, 0x10, 0b00010000)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task SMB5()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                smb5 $10
                stp")
            .Setup(e => e.Memory[0x10] = 0x00)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xd7)
            .Is(MemoryAreas.Ram, 0x10, 0b00100000)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task SMB6()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                smb6 $10
                stp")
            .Setup(e => e.Memory[0x10] = 0x00)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xe7)
            .Is(MemoryAreas.Ram, 0x10, 0b01000000)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task SMB7()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                smb7 $10
                stp")
            .Setup(e => e.Memory[0x10] = 0x00)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xf7)
            .Is(MemoryAreas.Ram, 0x10, 0b10000000)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }
}