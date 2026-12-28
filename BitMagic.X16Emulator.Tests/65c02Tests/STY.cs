using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BitMagic.X16Emulator.Tests;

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
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x84, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x10]);
        emulator.AssertState(0x00, 0x00, 0x44, 0x813, 3);
        emulator.AssertFlags(false, false, false, false);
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
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x94, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x20]);
        emulator.AssertState(0x00, 0x10, 0x44, 0x813, 4);
        emulator.AssertFlags(false, false, false, false);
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
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x94, emulator.Memory[0x810]);
        Assert.AreEqual(0xa0, emulator.Memory[0x811]);

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x10]);
        emulator.AssertState(0x00, 0x70, 0x44, 0x813, 4);
        emulator.AssertFlags(false, false, false, false);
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
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x8c, emulator.Memory[0x810]);
        Assert.AreEqual(0x00, emulator.Memory[0x811]);
        Assert.AreEqual(0x01, emulator.Memory[0x812]);

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x100]);
        emulator.AssertState(0x00, 0x00, 0x44, 0x814, 4);
        emulator.AssertFlags(false, false, false, false);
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
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x100]);
        emulator.AssertState(0x00, 0x00, 0x44, 0x814, 4);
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
                e.Y = 0x44;

                e.RomBank[0x00] = 0x8c;
                e.RomBank[0x01] = 0x00;
                e.RomBank[0x02] = 0x01;
                e.RomBank[0x03] = 0xdb;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x100]);
        emulator.AssertState(0x00, 0x00, 0x44, 0xc004);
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
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x100]);
        emulator.AssertState(0x00, 0x00, 0x44, 0xa004);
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
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x44, emulator.RamBank[0x100]);
        emulator.AssertState(0x00, 0x00, 0x44, 0xc004);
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
