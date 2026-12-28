using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class LSR
{
    [TestMethod]
    public async Task A()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr
                stp")
            .Setup(e => e.A = 0b00000010)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x4a, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0b00000001, 0x00, 0x00, 0x812, 2);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task A_OverflowPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr
                stp")
            .Setup(e =>
            {
                e.A = 0b10000010;
                e.Overflow = true;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x4a, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0b01000001, 0x00, 0x00, 0x812, 2);
        emulator.AssertFlags(false, false, true, false);
    }

    [TestMethod]
    public async Task A_NegativeReset()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr
                stp")
            .Setup(e =>
            {
                e.A = 0b00000010;
                e.Negative = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(0x01);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task A_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr
                stp")
            .Setup(e =>
            {
                e.A = 0b00000000;
                e.Negative = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(0x00);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task A_CarrySet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr
                stp")
            .Setup(e =>
            {
                e.A = 0b00000010;
                e.Carry = true;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x4a, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0b00000001, 0x00, 0x00, 0x812, 2);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task A_SetCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr
                stp")
            .Setup(e =>
            {
                e.A = 0b00000011;
                e.Carry = false;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x4a, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0b00000001, 0x00, 0x00, 0x812, 2);
        emulator.AssertFlags(false, false, false, true);
    }

    [TestMethod]
    public async Task A_ShiftZero_SetCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr
                stp")
            .Setup(e =>
            {
                e.A = 0b00000001;
                e.Carry = false;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x4a, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0b00000000, 0x00, 0x00, 0x812, 2);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task Abs()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr $1234
                stp")
            .Setup(e => e.Memory[0x1234] = 0b00000010)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x4e, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000001, emulator.Memory[0x1234]);

        emulator.AssertState(0x00, 0x00, 0x00, 0x814, 6);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Abs_NegativeReset()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr $1234
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0b00000010;
                e.Negative = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertFlags(false, false, false, false);
    }


    [TestMethod]
    public async Task Abs_OverflowPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr $1234
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0b10000010;
                e.Overflow = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertFlags(false, false, true, false);
    }

    [TestMethod]
    public async Task Abs_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr $1234
                stp")
            .Setup(e => e.Memory[0x1234] = 0b00000000)
            .Run();
        var emulator = run.Emulator;

        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Abs_CarrySet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr $1234
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0b00000010;
                e.Carry = true;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x4e, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000001, emulator.Memory[0x1234]);

        emulator.AssertState(0x00, 0x00, 0x00, 0x814, 6);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Abs_SetCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr $1234
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0b00000011;
                e.Carry = false;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x4e, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000001, emulator.Memory[0x1234]);

        emulator.AssertState(0x00, 0x00, 0x00, 0x814, 6);
        emulator.AssertFlags(false, false, false, true);
    }

    [TestMethod]
    public async Task Abs_ShiftZero_SetCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr $1234
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0b00000001;
                e.Carry = false;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x4e, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000000, emulator.Memory[0x1234]);

        emulator.AssertState(0x00, 0x00, 0x00, 0x814, 6);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task AbsX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr $1230, x
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0b00000010;
                e.X = 0x04;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x5e, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000001, emulator.Memory[0x1234]);

        emulator.AssertState(0x00, 0x04, 0x00, 0x814, 6);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task AbsX_CarrySet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr $1230, x
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0b00000010;
                e.Carry = true;
                e.X = 0x04;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x5e, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000001, emulator.Memory[0x1234]);

        emulator.AssertState(0x00, 0x04, 0x00, 0x814, 6);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task AbsX_SetCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr $1230, x
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0b00000011;
                e.Carry = false;
                e.X = 0x04;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x5e, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000001, emulator.Memory[0x1234]);

        emulator.AssertState(0x00, 0x04, 0x00, 0x814, 6);
        emulator.AssertFlags(false, false, false, true);
    }

    [TestMethod]
    public async Task AbsX_ShiftZero_SetCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr $1230, x
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0b00000001;
                e.Carry = false;
                e.X = 0x04;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x5e, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000000, emulator.Memory[0x1234]);

        emulator.AssertState(0x00, 0x04, 0x00, 0x814, 6);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task Zp()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr $12
                stp")
            .Setup(e => e.Memory[0x12] = 0b00000010)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x46, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000001, emulator.Memory[0x12]);

        emulator.AssertState(0x00, 0x00, 0x00, 0x813, 5);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Zp_CarrySet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr $12
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b00000010;
                e.Carry = true;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x46, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000001, emulator.Memory[0x12]);

        emulator.AssertState(0x00, 0x00, 0x00, 0x813, 5);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Zp_SetCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr $12
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b00000011;
                e.Carry = false;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x46, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000001, emulator.Memory[0x12]);

        emulator.AssertState(0x00, 0x00, 0x00, 0x813, 5);
        emulator.AssertFlags(false, false, false, true);
    }

    [TestMethod]
    public async Task Zp_ShiftZero_SetCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr $12
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b00000001;
                e.Carry = false;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x46, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000000, emulator.Memory[0x12]);

        emulator.AssertState(0x00, 0x00, 0x00, 0x813, 5);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task ZpX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr $10, x
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b00000010;
                e.X = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x56, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000001, emulator.Memory[0x12]);

        emulator.AssertState(0x00, 0x02, 0x00, 0x813, 6);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task ZpX_Wrap()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr $a0, x
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b00000010;
                e.X = 0x72;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x56, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000001, emulator.Memory[0x12]);

        emulator.AssertState(0x00, 0x72, 0x00, 0x813, 6);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task ZpX_CarrySet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr $10, x
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b00000010;
                e.Carry = true;
                e.X = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x56, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000001, emulator.Memory[0x12]);

        emulator.AssertState(0x00, 0x02, 0x00, 0x813, 6);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task ZpX_SetCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr $10, x
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b00000011;
                e.Carry = false;
                e.X = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x56, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000001, emulator.Memory[0x12]);

        emulator.AssertState(0x00, 0x02, 0x00, 0x813, 6);
        emulator.AssertFlags(false, false, false, true);
    }

    [TestMethod]
    public async Task ZpX_ShiftZero_SetCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr $10, x
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b00000001;
                e.Carry = false;
                e.X = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x56, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000000, emulator.Memory[0x12]);

        emulator.AssertState(0x00, 0x02, 0x00, 0x813, 6);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task Readonly_Abs()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr $c000
                stp")
            .Setup(e => e.RomBank[0x0000] = 0b00000010)
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0b00000010, emulator.RomBank[0x0000]);

        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Readonly_AbsSet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr $c000
                stp")
            .Setup(e => e.RomBank[0x0000] = 0b10000001)
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0b10000001, emulator.RomBank[0x0000]);

        emulator.AssertFlags(false, false, false, true);
    }

    [TestMethod]
    public async Task Readonly_AbsX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr $c000, x
                stp")
            .Setup(e =>
            {
                e.RomBank[0x0002] = 0b00000010;
                e.X = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0b00000010, emulator.RomBank[0x0002]);

        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Readonly_AbsXSet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lsr $c000, x
                stp")
            .Setup(e =>
            {
                e.RomBank[0x0002] = 0b10000001;
                e.X = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0b10000001, emulator.RomBank[0x0002]);

        emulator.AssertFlags(false, false, false, true);
    }
}