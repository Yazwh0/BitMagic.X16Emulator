using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class STY
{
    [TestMethod]
    public async Task ZeroPage()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                sty $10
                stp")
            .Setup(e => e.Y = 0x44)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x84, 0x10])
            .Is(MemoryAreas.Ram, 0x10, 0x44)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZeroPageX()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                sty $10, X
                stp")
            .Setup(e =>
            {
                e.X = 0x10;
                e.Y = 0x44;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x94, 0x10])
            .Is(MemoryAreas.Ram, 0x20, 0x44)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZeroPageX_Wrap()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                sty $a0, X
                stp")
            .Setup(e =>
            {
                e.X = 0x70;
                e.Y = 0x44;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x94, 0xa0])
            .Is(MemoryAreas.Ram, 0x10, 0x44)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Absolute()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                sty $100
                stp")
            .Setup(e => e.Y = 0x44)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x8c, 0x00, 0x01])
            .Is(MemoryAreas.Ram, 0x100, 0x44)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Absolute_PreserveFlags()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                sty $100
                stp")
            .Setup(e =>
            {
                e.Y = 0x44;
                e.Overflow = true;
                e.Carry = true;
                e.Zero = true;
                e.Negative = true;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x100, 0x44)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero, CpuFlags.Negative, CpuFlags.Overflow, CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Absolute_RomToRam()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                jmp $c000")
            .Setup(e =>
            {
                e.Y = 0x44;

                e.RomBank[0x00] = 0x8c;
                e.RomBank[0x01] = 0x00;
                e.RomBank[0x02] = 0x01;
                e.RomBank[0x03] = 0xdb;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x100, 0x44)
            .Is(Registers.A, 0x00)
            .StoppedAt(0xc004)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Absolute_BRamToRam()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                jmp $a000")
            .Setup(e =>
            {
                e.Y = 0x44;

                e.RamBank[0x00] = 0x8c;
                e.RamBank[0x01] = 0x00;
                e.RamBank[0x02] = 0x01;
                e.RamBank[0x03] = 0xdb;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x100, 0x44)
            .Is(Registers.A, 0x00)
            .StoppedAt(0xa004)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Absolute_RomToBRam()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                jmp $c000")
            .Setup(e =>
            {
                e.Y = 0x44;

                e.RomBank[0x00] = 0x8c;
                e.RomBank[0x01] = 0x00;
                e.RomBank[0x02] = 0xa1;
                e.RomBank[0x03] = 0xdb;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.BankedRam, 0x00a100, 0x44)
            .Is(Registers.A, 0x00)
            .StoppedAt(0xc004)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ReadOnly_Abs()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ldy #$ff
                sty $c000
                stp")
            .Setup(e => e.RomBank[0x0000] = 0x10)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x10, emulator.RomBank[0x0000]);
    }
}
