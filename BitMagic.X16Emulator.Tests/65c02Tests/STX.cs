using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class STX
{
    [TestMethod]
    public async Task ZeroPage()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                stx $10
                stp")
            .Setup(e => e.X = 0x44)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x86, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x10]);
        emulator.AssertState(0x00, 0x44, 0x00, 0x813, 3);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task ZeroPageY()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                stx $10, Y
                stp")
            .Setup(e =>
            {
                e.X = 0x44;
                e.Y = 0x10;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x96, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x20]);
        emulator.AssertState(0x00, 0x44, 0x10, 0x813, 4);
        emulator.AssertFlags(false, false, false, false);
    }


    [TestMethod]
    public async Task ZeroPageY_Wrap()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                stx $a0, Y
                stp")
            .Setup(e =>
            {
                e.X = 0x44;
                e.Y = 0x70;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x96, emulator.Memory[0x810]);
        Assert.AreEqual(0xa0, emulator.Memory[0x811]);

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x10]);
        emulator.AssertState(0x00, 0x44, 0x70, 0x813, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Absolute()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                stx $100
                stp")
            .Setup(e => e.X = 0x44)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x8e, emulator.Memory[0x810]);
        Assert.AreEqual(0x00, emulator.Memory[0x811]);
        Assert.AreEqual(0x01, emulator.Memory[0x812]);

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x100]);
        emulator.AssertState(0x00, 0x44, 0x00, 0x814, 4);
        emulator.AssertFlags(false, false, false, false);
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
                e.X = 0x44;

                e.RomBank[0x00] = 0x8e;
                e.RomBank[0x01] = 0x00;
                e.RomBank[0x02] = 0x01;
                e.RomBank[0x03] = 0xdb;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x100]);
        emulator.AssertState(0x00, 0x44, 0x00, 0xc004);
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
                e.X = 0x44;

                e.RamBank[0x00] = 0x8e;
                e.RamBank[0x01] = 0x00;
                e.RamBank[0x02] = 0x01;
                e.RamBank[0x03] = 0xdb;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x44, emulator.Memory[0x100]);
        emulator.AssertState(0x00, 0x44, 0x00, 0xa004);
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
                e.X = 0x44;

                e.RomBank[0x00] = 0x8e;
                e.RomBank[0x01] = 0x00;
                e.RomBank[0x02] = 0xa1;
                e.RomBank[0x03] = 0xdb;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x44, emulator.RamBank[0x100]);
        emulator.AssertState(0x00, 0x44, 0x00, 0xc004);
    }

    [TestMethod]
    public async Task ReadOnly_Abs()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ldx #$ff
                stx $c000
                stp")
            .Setup(e => e.RomBank[0x0000] = 0x10)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x10, emulator.RomBank[0x0000]);
    }
}
