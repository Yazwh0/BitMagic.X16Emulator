using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class JSR
{
    [TestMethod]
    public async Task Jsr()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jsr test
                stp
                .org $850
                .test:
                stp
                ")
            .Setup(e => e.StackPointer = 0x1ff)
            .Run();

        // Stack
        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x20)
            .Is(MemoryAreas.Ram, 0x1fe, [0x12, 0x08])
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x1fd)
            .Flags()
            .StoppedAt(0x851, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Jsr_RomBank()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jsr $c000
                stp
                ")
            .Setup(e =>
            {
                e.StackPointer = 0x1ff;
                e.RomBank[0x00] = 0xdb;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fe, [0x12, 0x08]) // the return address
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x1fd)
            .Flags()
            .StoppedAt(0xc001)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Jsr_RomBank_Change()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                sta $01
                jsr $c000
                stp
                ")
            .Setup(e =>
            {
                e.StackPointer = 0x1ff;
                e.RomBank[0x4000] = 0xdb;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x0001, 0x01)
            .Is(MemoryAreas.Ram, 0x01fe, [0x16, 0x08]) // the return address
            .Is(Registers.A, 0x01)
            .Is(Registers.Sp, 0x1fd)
            .Flags()
            .StoppedAt(0xc001)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Jsr_RamBank()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jsr $a000
                stp
                ")
            .Setup(e =>
            {
                e.StackPointer = 0x1ff;
                e.RamBank[0x00] = 0xdb;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fe, [0x12, 0x08]) // the return address
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x1fd)
            .Flags()
            .StoppedAt(0xa001)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Jsr_RamBank_Change()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                sta $00
                jsr $a000
                stp
                ")
            .Setup(e =>
            {
                e.StackPointer = 0x1ff;
                e.RamBank[0x2000] = 0xdb;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x0000, 0x01)
            .Is(MemoryAreas.Ram, 0x01fe, [0x16, 0x08]) // the return address
            .Is(Registers.A, 0x01)
            .Is(Registers.Sp, 0x1fd)
            .Flags()
            .StoppedAt(0xa001)
            .AssertNoOtherChangesExceptIo();
    }
}