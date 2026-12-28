using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BitMagic.X16Emulator.Tests;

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
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x48, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0xff, emulator.Memory[0x1fd]);
        emulator.AssertState(0xff, 0x00, 0x00, 0x812, 3);
        emulator.AssertFlags(false, false, false, false);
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
        var emulator = run.Emulator;

        Assert.AreEqual(0xff, emulator.Memory[0x1fd]);

        // emulation
        emulator.AssertState(0xff, 0x00, 0x00, 0xc002);
        emulator.AssertFlags(false, false, false, false);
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

        // compilation
        for (var i = 0x100; i < 0x200; i++)
            Assert.AreEqual(i - 0x100, emulator.Memory[i]);

        // emulation
        emulator.AssertState(0x00, 0xff, 0x00, stackPointer: 0x100);
        emulator.AssertFlags(true, false, false, false);
    }
}

