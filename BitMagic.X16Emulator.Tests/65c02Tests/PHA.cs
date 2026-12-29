using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class PHA
{
    [TestMethod]
    public async Task Pha()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                pha
                stp")
            .Setup(e => e.A = 0xff)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x48)
            .Is(MemoryAreas.Ram, 0x1fd, 0xff)
            .Is(Registers.A, 0xff)
            .Is(Registers.Sp, 0x1fc)
            .Flags()
            .StoppedAt(0x812, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Pha_FromRom()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                jmp $c000")
            .Setup(e =>
            {
                e.A = 0xff;

                e.RomBank[0x0000] = 0x48;
                e.RomBank[0x0001] = 0xdb;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x1fd, 0xff)
            .Is(Registers.A, 0xff)
            .Is(Registers.Sp, 0x1fc)
            .Flags()
            .StoppedAt(0xc002)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Pha_Full()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810       
                ldx #$ff
                txs         ; set sp to max
                lda #$ff
            .loop:                
                pha
                dec
                bne loop
                stp")
            .Setup(e => e.A = 0xff)
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(Registers.A, 0x00)
            .Is(Registers.X, 0xff)
            .Is(Registers.Sp, 0x100)
            .Flags(CpuFlags.Zero)
            .CanChange(MemoryAreas.Ram, 0x0101, 0x01ff)
            .AssertNoOtherChangesExceptIo();

        for (var i = 0x100; i < 0x200; i++)
            Assert.AreEqual(i - 0x100, emulator.Memory[i]);
    }
}

