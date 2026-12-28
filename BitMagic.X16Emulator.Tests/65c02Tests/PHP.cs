using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class PHP
{
    [TestMethod]
    public async Task Php_NoFlags()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                php
                stp").Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x08, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0x30, emulator.Memory[0x1fd]); 
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 3);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Php_Full()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                ldx #$ff
                txs
                lda #$ff
            .loop:
                php
                dec
                bne loop
                php
                stp").Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x32, emulator.Memory[0x100]);

        for (var i = 0x101; i < 0x180; i++)
            Assert.AreEqual(0x30, emulator.Memory[i]);

        for (var i = 0x180; i < 0x200; i++)
            Assert.AreEqual(0xb0, emulator.Memory[i]);

        emulator.AssertState(0x00, 0xff, 0x00, stackPointer: 0x1ff);
        emulator.AssertFlags(true, false, false, false, false, false);
    }

    [TestMethod]
    public async Task Php_Carry()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                php
                stp")
            .Setup(e => e.Carry = true)
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x31, emulator.Memory[0x1fd]);
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 3);
        emulator.AssertFlags(false, false, false, true, false, false);
    }

    [TestMethod]
    public async Task Php_Negative()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                php
                stp")
            .Setup(e => e.Negative = true)
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0xb0, emulator.Memory[0x1fd]);
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 3);
        emulator.AssertFlags(false, true, false, false, false, false);
    }

    [TestMethod]
    public async Task Php_Zero()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                php
                stp")
            .Setup(e => e.Zero = true)
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x32, emulator.Memory[0x1fd]);
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 3);
        emulator.AssertFlags(true, false, false, false, false, false);
    }

    [TestMethod]
    public async Task Php_InterruptDisable()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                php
                stp")
            .Setup(e => e.InterruptDisable = true)
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x34, emulator.Memory[0x1fd]);
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 3);
        emulator.AssertFlags(false, false, false, false, true, false);
    }

    [TestMethod]
    public async Task Php_Decimal()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                php
                stp")
            .Setup(e => e.Decimal = true)
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x38, emulator.Memory[0x1fd]);
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 3);
        emulator.AssertFlags(false, false, false, false, false, true);
    }

    [TestMethod]
    public async Task Php_Overflow()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                php
                stp")
            .Setup(e => e.Overflow = true)
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x70, emulator.Memory[0x1fd]);
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 3);
        emulator.AssertFlags(false, false, true, false, false, false);
    }

    [TestMethod]
    public async Task Php_All()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                php
                stp")
            .Setup(e =>
            {
                e.Zero = true;
                e.Negative = true;
                e.Carry= true;
                e.Decimal = true;
                e.InterruptDisable = true;
                e.Overflow = true;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0xff, emulator.Memory[0x1fd]);
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 3);
        emulator.AssertFlags(true, true, true, true, true, true);
    }
}

