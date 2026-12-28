using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class BIT
{
    [TestMethod]
    public async Task Imm_NoFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit #$01
                stp")
            .Setup(e => e.A = 0x03)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x89, emulator.Memory[0x810]);
        Assert.AreEqual(0x01, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x03, 0x00, 0x00, 0x813, 2);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Imm_Ignore_Accumulator()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit #$00
                stp")
            .Setup(e => e.A = 0x00)
            .Run();
        var emulator = run.Emulator;


        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x813, 2);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Imm_Ignore_Accumulator_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit #$80
                stp")
            .Setup(e => e.A = 0x00)
            .Run();
        var emulator = run.Emulator;


        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x813, 2);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Imm_Ignore_Accumulator_Overflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit #$40
                stp")
            .Setup(e => e.A = 0x00)
            .Run();
        var emulator = run.Emulator;


        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x813, 2);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Imm_Ignore_Accumulator_OverflowNegative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit #$c0
                stp")
            .Setup(e => e.A = 0x00)
            .Run();
        var emulator = run.Emulator;


        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x813, 2);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Imm_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit #$01
                stp")
            .Setup(e => e.A = 0x02)
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Imm_Zero_PreserveCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit #$01
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Carry = true;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task Imm_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit #$81
                stp")
            .Setup(e => e.A = 0x82)
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Imm_Overflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit #$41
                stp")
            .Setup(e => e.A = 0x42)
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Imm_FlagPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit #$01
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Decimal = true;
                e.Carry = true;
                e.InterruptDisable = true;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertFlags(false, false, false, true, true, true);
    }

    [TestMethod]
    public async Task Abs_NoFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Memory[0x1234] = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x2c, emulator.Memory[0x810]);
        Assert.AreEqual(0x34, emulator.Memory[0x811]);
        Assert.AreEqual(0x12, emulator.Memory[0x812]);

        // emulation
        emulator.AssertState(0x03, 0x00, 0x00, 0x814, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Abs_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x1234] = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Abs_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x82;
                e.Memory[0x1234] = 0x81;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task Abs_Overflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x42;
                e.Memory[0x1234] = 0x41;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertFlags(false, false, true, false);
    }

    [TestMethod]
    public async Task Abs_OverflowAndZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x20;
                e.Memory[0x1234] = 0x40;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertFlags(true, false, true, false);
    }

    [TestMethod]
    public async Task Abs_FlagPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Decimal = true;
                e.Carry = true;
                e.InterruptDisable = true;
                e.Memory[0x1234] = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertFlags(false, false, false, true, true, true);
    }


    [TestMethod]
    public async Task Abs_FromRom()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $c000
                ")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x1234] = 0x01;
                e.RomBank[0x0000] = 0x2c;
                e.RomBank[0x0001] = 0x34;
                e.RomBank[0x0002] = 0x12;
                e.RomBank[0x0003] = 0xdb;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x02, 0x00, 0x00, 0xc004);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task AbsX_NoFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $1230, x
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Memory[0x1234] = 0x01;
                e.X = 0x04;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x3c, emulator.Memory[0x810]);
        Assert.AreEqual(0x30, emulator.Memory[0x811]);
        Assert.AreEqual(0x12, emulator.Memory[0x812]);

        // emulation
        emulator.AssertState(0x03, 0x04, 0x00, 0x814, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task AbsX_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $1230, x
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x1234] = 0x01;
                e.X = 0x04;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task AbsX_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $1230, x
                stp")
            .Setup(e =>
            {
                e.A = 0x82;
                e.Memory[0x1234] = 0x81;
                e.X = 0x04;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task AbsX_Overflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $1230, x
                stp")
            .Setup(e =>
            {
                e.A = 0x42;
                e.Memory[0x1234] = 0x41;
                e.X = 0x04;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertFlags(false, false, true, false);
    }

    [TestMethod]
    public async Task AbsX_FlagPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $1230, x
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Decimal = true;
                e.Carry = true;
                e.InterruptDisable = true;
                e.Memory[0x1234] = 0x01;
                e.X = 0x04;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertFlags(false, false, false, true, true, true);
    }

    [TestMethod]
    public async Task Zp_NoFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $12
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Memory[0x12] = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x24, emulator.Memory[0x810]);
        Assert.AreEqual(0x12, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x03, 0x00, 0x00, 0x813, 3);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Zp_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $12
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x12] = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Zp_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $12
                stp")
            .Setup(e =>
            {
                e.A = 0x82;
                e.Memory[0x12] = 0x81;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task Zp_Overflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $12
                stp")
            .Setup(e =>
            {
                e.A = 0x42;
                e.Memory[0x12] = 0x41;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertFlags(false, false, true, false);
    }

    [TestMethod]
    public async Task Zp_FlagPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $12
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Decimal = true;
                e.Carry = true;
                e.InterruptDisable = true;
                e.Memory[0x12] = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertFlags(false, false, false, true, true, true);
    }

    [TestMethod]
    public async Task ZpX_NoFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $10, x
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Memory[0x12] = 0x01;
                e.X = 2;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x34, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x03, 0x02, 0x00, 0x813, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task ZpX_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $10, x
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x12] = 0x01;
                e.X = 2;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task ZpX_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $10, x
                stp")
            .Setup(e =>
            {
                e.A = 0x82;
                e.Memory[0x12] = 0x81;
                e.X = 2;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task ZpX_Overflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $10, x
                stp")
            .Setup(e =>
            {
                e.A = 0x42;
                e.Memory[0x12] = 0x41;
                e.X = 2;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertFlags(false, false, true, false);
    }

    [TestMethod]
    public async Task ZpX_FlagPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                bit $10, x
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Decimal = true;
                e.Carry = true;
                e.InterruptDisable = true;
                e.Memory[0x12] = 0x01;
                e.X = 2;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertFlags(false, false, false, true, true, true);
    }
}