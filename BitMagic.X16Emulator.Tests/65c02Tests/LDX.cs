using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class LDX
{
    [TestMethod]
    public async Task Immediate()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                ldx #$44
                stp").Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xa2, emulator.Memory[0x810]);
        Assert.AreEqual(0x44, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x00, 0x44, 0x00, 0x813, 2);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Immediate_PreserveFlags()
    {
            
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                ldx #$44
                stp")
            .Setup(e =>
            {
                e.Carry = true;
                e.Decimal = true;
                e.InterruptDisable = true;
                e.Overflow = true;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x00, 0x44, 0x00, 0x813, 2);
        emulator.AssertFlags(false, false, true, true, true, true);
    }

    [TestMethod]
    public async Task Immediate_ZeroFlag()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                ldx #$0
                stp").Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xa2, emulator.Memory[0x810]);
        Assert.AreEqual(0x00, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x813, 2);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Immediate_NegativeFlag()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                ldx #$ff
                stp").Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xa2, emulator.Memory[0x810]);
        Assert.AreEqual(0xff, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x00, 0xff, 0x00, 0x813, 2);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task ZeroPage()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                ldx $10
                stp")
            .Setup(e => e.Memory[0x10] = 0x44)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xa6, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x00, 0x44, 0x00, 0x813, 3);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task ZeroPage_PreserveFlags()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                ldx $10
                stp")
            .Setup(e =>
            {
                e.Memory[0x10] = 0x44;
                e.Carry = true;
                e.Decimal = true;
                e.InterruptDisable = true;
                e.Overflow = true;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x00, 0x44, 0x00, 0x813, 3);
        emulator.AssertFlags(false, false, true, true, true, true);
    }

    [TestMethod]
    public async Task ZeroPageY()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                ldx $10, Y
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0x44;
                e.Y = 2;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xb6, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x00, 0x44, 0x02, 0x813, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task ZeroPageY_Wrap()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                ldx $a0, Y
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0x44;
                e.Y = 0x72;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xb6, emulator.Memory[0x810]);
        Assert.AreEqual(0xa0, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x00, 0x44, 0x72, 0x813, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Absolute()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                ldx $400
                stp")
            .Setup(e => e.Memory[0x400] = 0x44)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xae, emulator.Memory[0x810]);
        Assert.AreEqual(0x00, emulator.Memory[0x811]);
        Assert.AreEqual(0x04, emulator.Memory[0x812]);

        // emulation
        emulator.AssertState(0x00, 0x44, 0x00, 0x814, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task AbsoluteY()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                ldx $400, Y
                stp")
            .Setup(e =>
            {
                e.Memory[0x402] = 0x44;
                e.Y = 2;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xbe, emulator.Memory[0x810]);
        Assert.AreEqual(0x00, emulator.Memory[0x811]);
        Assert.AreEqual(0x04, emulator.Memory[0x812]);

        // emulation
        emulator.AssertState(0x00, 0x44, 0x02, 0x814, 4);
        emulator.AssertFlags(false, false, false, false);
    }
}
