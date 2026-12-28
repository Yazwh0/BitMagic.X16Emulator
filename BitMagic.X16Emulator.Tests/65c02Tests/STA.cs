using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class STA
{
    [TestMethod]
    public async Task ZeroPage()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                sta $10
                stp")
            .Setup(e => e.A = 0x44)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x85, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x10]);
        emulator.AssertState(0x44, 0x00, 0x00, 0x813, 3);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task ZeroPage_RomToZp()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                jmp $c000")
            .Setup(e =>
            {
                e.A = 0x44;

                e.RomBank[0x0000] = 0x85;
                e.RomBank[0x0001] = 0x10;
                e.RomBank[0x0002] = 0xdb;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x10]);
        emulator.AssertState(0x44, 0x00, 0x00, 0xc003);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task ZeroPage_RomToZp_RomBank()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                jmp $c000")
            .Setup(e =>
            {
                e.A = 0x02;

                e.RomBank[0x0000] = 0x85;
                e.RomBank[0x0001] = 0x01;
                e.RomBank[0x4000 * 2 + 0x0002] = 0xdb; // bank changes under PC
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x02, emulator.Memory[0x01]);
        emulator.AssertState(0x02, 0x00, 0x00, 0xc003);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task ZeroPage_RomToZp_RamBank()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                jmp $a000")
            .Setup(e =>
            {
                e.A = 0x02;

                e.RamBank[0x0000] = 0x85;
                e.RamBank[0x0001] = 0x00;
                e.RamBank[0x2000 * 2 + 0x0002] = 0xdb; // bank changes under PC
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x02, emulator.Memory[0x00]);
        emulator.AssertState(0x02, 0x00, 0x00, 0xa003);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task ZeroPage_BRamToZp()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                jmp $a000")
            .Setup(e =>
            {
                e.A = 0x44;

                e.RamBank[0x0000] = 0x85;
                e.RamBank[0x0001] = 0x10;
                e.RamBank[0x0002] = 0xdb;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x10]);
        emulator.AssertState(0x44, 0x00, 0x00, 0xa003);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task ZeroPageX()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                sta $10, X
                stp")
            .Setup(e =>
            {
                e.A = 0x44;
                e.X = 0x10;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x95, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x20]);
        emulator.AssertState(0x44, 0x10, 0x00, 0x813, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task ZeroPageX_Wrap()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                sta $a0, X
                stp")
            .Setup(e =>
            {
                e.A = 0x44;
                e.X = 0x70;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x95, emulator.Memory[0x810]);
        Assert.AreEqual(0xa0, emulator.Memory[0x811]);

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x10]);
        emulator.AssertState(0x44, 0x70, 0x00, 0x813, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Absolute()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                sta $100
                stp")
            .Setup(e => e.A = 0x44)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x8d, emulator.Memory[0x810]);
        Assert.AreEqual(0x00, emulator.Memory[0x811]);
        Assert.AreEqual(0x01, emulator.Memory[0x812]);

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x100]);
        emulator.AssertState(0x44, 0x00, 0x00, 0x814, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Absolute_PreserveFlags ()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                sta $100
                stp")
            .Setup(e =>
            {
                e.A = 0x44;
                e.Carry = true;
                e.Zero = true;
                e.Negative = true;
                e.Overflow = true;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x100]);
        emulator.AssertState(0x44, 0x00, 0x00, 0x814, 4);
        emulator.AssertFlags(true, true, true, true);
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
                e.A = 0x44;

                e.RomBank[0x00] = 0x8d;
                e.RomBank[0x01] = 0x00;
                e.RomBank[0x02] = 0x01;
                e.RomBank[0x03] = 0xdb;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x100]);
        emulator.AssertState(0x44, 0x00, 0x00, 0xc004);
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
                e.A = 0x44;

                e.RamBank[0x00] = 0x8d;
                e.RamBank[0x01] = 0x00;
                e.RamBank[0x02] = 0x01;
                e.RamBank[0x03] = 0xdb;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x100]);
        emulator.AssertState(0x44, 0x00, 0x00, 0xa004);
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
                e.A = 0x44;

                e.RomBank[0x00] = 0x8d;
                e.RomBank[0x01] = 0x00;
                e.RomBank[0x02] = 0xa1;
                e.RomBank[0x03] = 0xdb;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x44, emulator.RamBank[0x100]);
        emulator.AssertState(0x44, 0x00, 0x00, 0xc004);
    }

    [TestMethod]
    public async Task AbsoluteX()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                sta $100, X
                stp")
            .Setup(e =>
            {
                e.A = 0x44;
                e.X = 0x05;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x9d, emulator.Memory[0x810]);
        Assert.AreEqual(0x00, emulator.Memory[0x811]);
        Assert.AreEqual(0x01, emulator.Memory[0x812]);

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x105]);
        emulator.AssertState(0x44, 0x05, 0x00, 0x814, 5);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task AbsoluteX_FromRom()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                jmp $c000")
            .Setup(e =>
            {
                e.A = 0x44;
                e.X = 0x05;

                e.RomBank[0x0000] = 0x9d;
                e.RomBank[0x0001] = 0x00;
                e.RomBank[0x0002] = 0x01;
                e.RomBank[0x0003] = 0xdb;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x105]);
        emulator.AssertState(0x44, 0x05, 0x00, 0xc004);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task AbsoluteY()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                sta $100, Y
                stp")
            .Setup(e =>
            {
                e.A = 0x44;
                e.Y = 0x05;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x99, emulator.Memory[0x810]);
        Assert.AreEqual(0x00, emulator.Memory[0x811]);
        Assert.AreEqual(0x01, emulator.Memory[0x812]);

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x105]);
        emulator.AssertState(0x44, 0x00, 0x05, 0x814, 5);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task IndirectX()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                sta ($10, X)
                stp")
            .Setup(e =>
            {
                e.A = 0x44;
                e.X = 0x10;

                e.Memory[0x20] = 0x05;
                e.Memory[0x21] = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x81, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x105]);
        emulator.AssertState(0x44, 0x10, 0x00, 0x813, 6);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task IndirectX_Wrap()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                sta ($a0, X)
                stp")
            .Setup(e =>
            {
                e.A = 0x44;
                e.X = 0x70;

                e.Memory[0x10] = 0x05;
                e.Memory[0x11] = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x81, emulator.Memory[0x810]);
        Assert.AreEqual(0xa0, emulator.Memory[0x811]);

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x105]);
        emulator.AssertState(0x44, 0x70, 0x00, 0x813, 6);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task IndirectY()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                sta ($10), Y
                stp")
            .Setup(e =>
            {
                e.A = 0x44;
                e.Y = 0x10;

                e.Memory[0x10] = 0x05;
                e.Memory[0x11] = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x91, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x115]);
        emulator.AssertState(0x44, 0x00, 0x10, 0x813);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task IndirectY_Load()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                ldx #00
                .loop:
                sta ($10), Y
                inc
                inc $10
                bne no_change
                inc $11
                .no_change:

                dex
                bne loop

                ; second loop
                .loop2:
                sta ($10), Y
                inc
                inc $10
                bne no_change2
                inc $11
                .no_change2:

                dex
                bne loop2

                stp")
            .Setup(e =>
            {
                e.A = 0x00;

                e.Memory[0x10] = 0x00;
                e.Memory[0x11] = 0x05;
            })
            .Run();
        var emulator = run.Emulator;

        Console.WriteLine($"{emulator.Memory[0x11]:X2}{emulator.Memory[0x10]:X2}");

        for(var i = 0; i < 16; i++)
        {
            for(var j = 0; j < 16; j++)
            {
                Console.Write($"{emulator.Memory[0x500 + (i * 16) + j]:X2} ");
            }
            Console.WriteLine();
        }
        for (var i = 0; i < 16; i++)
        {
            for (var j = 0; j < 16; j++)
            {
                Console.Write($"{emulator.Memory[0x600 + (i * 16) + j]:X2} ");
            }
            Console.WriteLine();
        }

        for (var i = 0; i < 256; i++)
        {
            Assert.AreEqual(i, emulator.Memory[0x500 +i]);
        }
        for (var i = 0; i < 256; i++)
        {
            Assert.AreEqual(i, emulator.Memory[0x600 + i]);
        }
    }

    [TestMethod]
    public async Task IndirectY_FromRom()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                jmp $c000")
            .Setup(e =>
            {
                e.A = 0x44;
                e.Y = 0x10;

                e.Memory[0x10] = 0x05;
                e.Memory[0x11] = 0x01;

                e.RomBank[0x0000] = 0x91;
                e.RomBank[0x0001] = 0x10;
                e.RomBank[0x0002] = 0xdb;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x115]);
        emulator.AssertState(0x44, 0x00, 0x10, 0xc003);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task IndirectZP()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                sta ($10)
                stp")
            .Setup(e =>
            {
                e.A = 0x44;

                e.Memory[0x10] = 0x05;
                e.Memory[0x11] = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x92, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x105]);
        emulator.AssertState(0x44, 0x00, 0x00, 0x813, 5);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task ReadOnly_Abs()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #$ff
                sta $c000
                stp")
            .Setup(e => e.RomBank[0x0000] = 0x10)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x10, emulator.RomBank[0x0000]);
    }

    [TestMethod]
    public async Task ReadOnly_AbsX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #$ff
                sta $c000, x
                stp")
            .Setup(e =>
            {
                e.RomBank[0x0001] = 0x10;
                e.X = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x10, emulator.RomBank[0x0001]);
    }

    [TestMethod]
    public async Task ReadOnly_AbsY()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #$ff
                sta $c000, y
                stp")
            .Setup(e =>
            {
                e.RomBank[0x0001] = 0x10;
                e.Y = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x10, emulator.RomBank[0x0001]);
    }

    [TestMethod]
    public async Task ReadOnly_Ind()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #$ff
                sta ($20)
                stp")
            .Setup(e =>
            {
                e.RomBank[0x0000] = 0x10;
                e.Memory[0x20] = 0x00;
                e.Memory[0x21] = 0xc0;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x10, emulator.RomBank[0x0000]);
    }

    [TestMethod]
    public async Task ReadOnly_IndX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #$ff
                sta ($1e, x)
                stp")
            .Setup(e =>
            {
                e.RomBank[0x0000] = 0x10;
                e.Memory[0x20] = 0x00;
                e.Memory[0x21] = 0xc0;
                e.X = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x10, emulator.RomBank[0x0000]);
    }

    [TestMethod]
    public async Task ReadOnly_IndY()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #$ff
                sta ($20), y
                stp")
            .Setup(e =>
            {
                e.RomBank[0x0002] = 0x10;
                e.Memory[0x20] = 0x00;
                e.Memory[0x21] = 0xc0;
                e.Y = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x10, emulator.RomBank[0x0002]);
    }
}
