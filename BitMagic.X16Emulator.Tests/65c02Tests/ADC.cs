using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class ADC
{
    [TestMethod]
    public async Task Imm()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc #$03
                stp")
            .Setup(e => e.A = 0x02)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x69, emulator.Memory[0x810]);
        Assert.AreEqual(0x03, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x05, 0x00, 0x00, 0x813, 2);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Imm_WithCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc #$03
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Carry = true;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x06, 0x00, 0x00, 0x813, 2);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Imm_DoNothing()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc #0
                stp")
            .Setup(e =>
            {
                e.A = 0x0;
                e.Carry = false;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x813, 2);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Imm_ZeroCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc #$fe
                stp")
            .Setup(e => e.A = 0x02)
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x813, 2);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task Imm_NegativeOverflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc #$70
                stp")
            .Setup(e => e.A = 0x12)
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x82, 0x00, 0x00, 0x813, 2);
        emulator.AssertFlags(false, true, true, false);
    }

    [TestMethod]
    public async Task Abs()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x1234] = 0x03;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x6d, emulator.Memory[0x810]);
        Assert.AreEqual(0x34, emulator.Memory[0x811]);
        Assert.AreEqual(0x12, emulator.Memory[0x812]);

        // emulation
        emulator.AssertState(0x05, 0x00, 0x00, 0x814, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Abs_DoNothing()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.Memory[0x1234] = 0x00;
                e.Carry = false;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x814, 4);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Abs_FromRom()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $c000")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x1234] = 0x03;

                e.RomBank[0x0000] = 0x6d;
                e.RomBank[0x0001] = 0x34;
                e.RomBank[0x0002] = 0x12;
                e.RomBank[0x0003] = 0xdb;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x05, 0x00, 0x00, 0xc004);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Abs_WithCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Carry = true;
                e.Memory[0x1234] = 0x03;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x06, 0x00, 0x00, 0x814, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Abs_ZeroCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x1234] = 0xfe;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x814, 4);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task Abs_NegativeOverflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x12;
                e.Memory[0x1234] = 0x70;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x82, 0x00, 0x00, 0x814, 4);
        emulator.AssertFlags(false, true, true, false);
    }

    [TestMethod]
    public async Task AbsX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1230, x
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.X = 0x04;
                e.Memory[0x1234] = 0x03;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x7d, emulator.Memory[0x810]);
        Assert.AreEqual(0x30, emulator.Memory[0x811]);
        Assert.AreEqual(0x12, emulator.Memory[0x812]);

        // emulation
        emulator.AssertState(0x05, 0x04, 0x00, 0x814, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task AbsX_PageChange()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $11f0, x
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.X = 0x44;
                e.Memory[0x1234] = 0x03;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x05, 0x44, 0x00, 0x814, 5);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task AbsX_WithCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1230, x
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.X = 0x04;
                e.Carry = true;
                e.Memory[0x1234] = 0x03;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x06, 0x04, 0x00, 0x814, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task AbsX_ZeroCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1230, x
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.X = 0x04;
                e.Memory[0x1234] = 0xfe;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x00, 0x04, 0x00, 0x814, 4);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task AbsX_NegativeOverflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1230, x
                stp")
            .Setup(e =>
            {
                e.A = 0x12;
                e.X = 0x04;
                e.Memory[0x1234] = 0x70;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x82, 0x04, 0x00, 0x814, 4);
        emulator.AssertFlags(false, true, true, false);
    }

    [TestMethod]
    public async Task AbsY()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1230, y
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Y = 0x04;
                e.Memory[0x1234] = 0x03;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x79, emulator.Memory[0x810]);
        Assert.AreEqual(0x30, emulator.Memory[0x811]);
        Assert.AreEqual(0x12, emulator.Memory[0x812]);

        // emulation
        emulator.AssertState(0x05, 0x00, 0x04, 0x814, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task AbsY_PageChange()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $11f0, y
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Y = 0x44;
                e.Memory[0x1234] = 0x03;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x05, 0x00, 0x44, 0x814, 5);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task AbsY_WithCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1230, y
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Y = 0x04;
                e.Carry = true;
                e.Memory[0x1234] = 0x03;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x06, 0x00, 0x04, 0x814, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task AbsY_ZeroCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1230, y
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Y = 0x04;
                e.Memory[0x1234] = 0xfe;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x00, 0x00, 0x04, 0x814, 4);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task AbsY_Overflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1230, y
                stp")
            .Setup(e =>
            {
                e.A = 0xfe;
                e.Y = 0x04;
                e.Memory[0x1234] = 0xfe;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        //emulator.DisplayState();
        emulator.AssertState(0xfc, 0x00, 0x04, 0x814, 4);
        emulator.AssertFlags(false, true, false, true);
    }

    [TestMethod]
    public async Task AbsY_NegativeOverflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $1230, y
                stp")
            .Setup(e =>
            {
                e.A = 0x12;
                e.Y = 0x04;
                e.Memory[0x1234] = 0x70;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x82, 0x00, 0x04, 0x814, 4);
        emulator.AssertFlags(false, true, true, false);
    }

    [TestMethod]
    public async Task Zp()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $12
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x12] = 0x03;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x65, emulator.Memory[0x810]);
        Assert.AreEqual(0x12, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x05, 0x00, 0x00, 0x813, 3);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Zp_WithCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $12
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Carry = true;
                e.Memory[0x12] = 0x03;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x06, 0x00, 0x00, 0x813, 3);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Zp_ZeroCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $12
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x12] = 0xfe;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x813, 3);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task Zp_NegativeOverflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $12
                stp")
            .Setup(e =>
            {
                e.A = 0x12;
                e.Memory[0x12] = 0x70;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x82, 0x00, 0x00, 0x813, 3);
        emulator.AssertFlags(false, true, true, false);
    }

    [TestMethod]
    public async Task ZpX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $10, x
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x12] = 0x03;
                e.X = 2;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x75, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x05, 0x02, 0x00, 0x813, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task ZpX_WithCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $10, x
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Carry = true;
                e.Memory[0x12] = 0x03;
                e.X = 2;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x06, 0x02, 0x00, 0x813, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task ZpX_ZeroCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $10, x
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x12] = 0xfe;
                e.X = 2;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x00, 0x02, 0x00, 0x813, 4);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task ZpX_NegativeOverflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $10, x
                stp")
            .Setup(e =>
            {
                e.A = 0x12;
                e.Memory[0x12] = 0x70;
                e.X = 2;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x82, 0x02, 0x00, 0x813, 4);
        emulator.AssertFlags(false, true, true, false);
    }

    [TestMethod]
    public async Task ZpX_Wrap()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc $a0, x
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x12] = 0x03;
                e.X = 0x72;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x05, 0x72, 0x00, 0x813, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Ind()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($10)
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x1234] = 0x03;
                e.Memory[0x10] = 0x34;
                e.Memory[0x11] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x72, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x05, 0x00, 0x00, 0x813, 5);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Ind_WithCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($10)
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Carry = true;
                e.Memory[0x1234] = 0x03;
                e.Memory[0x10] = 0x34;
                e.Memory[0x11] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x06, 0x00, 0x00, 0x813, 5);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Ind_ZeroCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($10)
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x1234] = 0xfe;
                e.Memory[0x10] = 0x34;
                e.Memory[0x11] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x813, 5);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task Ind_NegativeOverflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($10)
                stp")
            .Setup(e =>
            {
                e.A = 0x12;
                e.Memory[0x1234] = 0x70;
                e.Memory[0x10] = 0x34;
                e.Memory[0x11] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x82, 0x00, 0x00, 0x813, 5);
        emulator.AssertFlags(false, true, true, false);
    }

    [TestMethod]
    public async Task IndX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($0f, x)
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.X = 0x01;
                e.Memory[0x1234] = 0x03;
                e.Memory[0x10] = 0x34;
                e.Memory[0x11] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x61, emulator.Memory[0x810]);
        Assert.AreEqual(0x0f, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x05, 0x01, 0x00, 0x813, 6);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task IndX_Wrap()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($a0, x)
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x1234] = 0x03;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
                e.X = 0x72;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x05, 0x72, 0x00, 0x813, 6);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task IndX_WithCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($0f, x)
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.X = 0x01;
                e.Carry = true;
                e.Memory[0x1234] = 0x03;
                e.Memory[0x10] = 0x34;
                e.Memory[0x11] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x06, 0x01, 0x00, 0x813, 6);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task IndX_ZeroCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($0f, x)
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.X = 0x01;
                e.Memory[0x1234] = 0xfe;
                e.Memory[0x10] = 0x34;
                e.Memory[0x11] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x00, 0x01, 0x00, 0x813, 6);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task IndX_NegativeOverflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($0f, x)
                stp")
            .Setup(e =>
            {
                e.A = 0x12;
                e.X = 0x01;
                e.Memory[0x1234] = 0x70;
                e.Memory[0x10] = 0x34;
                e.Memory[0x11] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x82, 0x01, 0x00, 0x813, 6);
        emulator.AssertFlags(false, true, true, false);
    }


    [TestMethod]
    public async Task IndY()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($10), y
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Y = 0x04;
                e.Memory[0x1234] = 0x03;
                e.Memory[0x10] = 0x30;
                e.Memory[0x11] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x71, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x05, 0x00, 0x04, 0x813, 5);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task IndY_Page()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($10),y
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x1234] = 0x03;
                e.Memory[0x10] = 0xf0;
                e.Memory[0x11] = 0x11;
                e.Y = 0x44;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x05, 0x00, 0x44, 0x813, 6);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task IndY_WithCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($0f), y
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Y = 0x04;
                e.Carry = true;
                e.Memory[0x1234] = 0x03;
                e.Memory[0x10] = 0x30;
                e.Memory[0x11] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x03, 0x00, 0x04, 0x813, 5);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task IndY_ZeroCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($10), y
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Y = 0x04;
                e.Memory[0x1234] = 0xfe;
                e.Memory[0x10] = 0x30;
                e.Memory[0x11] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x00, 0x00, 0x04, 0x813, 5);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task IndY_NegativeOverflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc ($10), y
                stp")
            .Setup(e =>
            {
                e.A = 0x12;
                e.Y = 0x04;
                e.Memory[0x1234] = 0x70;
                e.Memory[0x10] = 0x30;
                e.Memory[0x11] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x82, 0x00, 0x04, 0x813, 5);
        emulator.AssertFlags(false, true, true, false);
    }
}