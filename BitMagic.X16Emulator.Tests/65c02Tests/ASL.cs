using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class ASL
{
    [TestMethod]
    public async Task A()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl
                stp")
            .Setup(e => e.A = 0b00000010)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x0a, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0b00000100, 0x00, 0x00, 0x812, 2);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task A_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl
                stp")
            .Setup(e => e.A = 0b10000000)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x0a, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0b00000000, 0x00, 0x00, 0x812, 2);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task A_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl
                stp")
            .Setup(e => e.A = 0b01000000)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x0a, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0b10000000, 0x00, 0x00, 0x812, 2);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task A_CarrySet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl
                stp")
            .Setup(e =>
            {
                e.A = 0b00000010;
                e.Carry = true;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x0a, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0b00000100, 0x00, 0x00, 0x812, 2);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task A_SetCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl
                stp")
            .Setup(e =>
            {
                e.A = 0b10000010;
                e.Carry = false;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x0a, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0b00000100, 0x00, 0x00, 0x812, 2);
        emulator.AssertFlags(false, false, false, true);
    }

    [TestMethod]
    public async Task Abs()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl $1234
                stp")
            .Setup(e => e.Memory[0x1234] = 0b00000010)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x0e, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000100, emulator.Memory[0x1234]);

        emulator.AssertState(0x00, 0x00, 0x00, 0x814, 6);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Abs_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl $1234
                stp")
            .Setup(e => e.Memory[0x1234] = 0b01000000)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x0e, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b10000000, emulator.Memory[0x1234]);

        emulator.AssertState(0x00, 0x00, 0x00, 0x814, 6);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task Abs_Clear()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl $1234
                stp")
            .Setup(e => e.Memory[0x1234] = 0b10000000)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x0e, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000000, emulator.Memory[0x1234]);

        emulator.AssertState(0x00, 0x00, 0x00, 0x814, 6);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task Abs_AllClear()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl $1234
                stp")
            .Setup(e => e.Memory[0x1234] = 0b00000000)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x0e, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000000, emulator.Memory[0x1234]);

        emulator.AssertState(0x00, 0x00, 0x00, 0x814, 6);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Abs_CarrySet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl $1234
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0b00000010;
                e.Carry = true;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x0e, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000100, emulator.Memory[0x1234]);

        emulator.AssertState(0x00, 0x00, 0x00, 0x814, 6);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Abs_SetCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl $1234
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0b10000010;
                e.Carry = false;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x0e, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000100, emulator.Memory[0x1234]);

        emulator.AssertState(0x00, 0x00, 0x00, 0x814, 6);
        emulator.AssertFlags(false, false, false, true);
    }

    [TestMethod]
    public async Task AbsX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl $1230, X
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0b00000010;
                e.X = 4;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x1e, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000100, emulator.Memory[0x1234]);

        emulator.AssertState(0x00, 0x04, 0x00, 0x814, 6);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task AbsX_CarrySet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl $1230, X
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0b00000010;
                e.Carry = true;
                e.X = 4;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x1e, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000100, emulator.Memory[0x1234]);

        emulator.AssertState(0x00, 0x04, 0x00, 0x814, 6);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task AbsX_SetCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl $1230, X
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0b10000010;
                e.Carry = false;
                e.X = 4;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x1e, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000100, emulator.Memory[0x1234]);

        emulator.AssertState(0x00, 0x04, 0x00, 0x814, 6);
        emulator.AssertFlags(false, false, false, true);
    }

    [TestMethod]
    public async Task Zp()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl $12
                stp")
            .Setup(e => e.Memory[0x12] = 0b00000010)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x06, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000100, emulator.Memory[0x12]);

        emulator.AssertState(0x00, 0x00, 0x00, 0x813, 5);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Zp_CarrySet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl $12
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b00000010;
                e.Carry = true;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x06, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000100, emulator.Memory[0x12]);

        emulator.AssertState(0x00, 0x00, 0x00, 0x813, 5);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Zp_SetCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl $12
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b10000010;
                e.Carry = false;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x06, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000100, emulator.Memory[0x12]);

        emulator.AssertState(0x00, 0x00, 0x00, 0x813, 5);
        emulator.AssertFlags(false, false, false, true);
    }

    [TestMethod]
    public async Task Zpx()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl $10, X
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b00000010;
                e.X = 2;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x16, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000100, emulator.Memory[0x12]);

        emulator.AssertState(0x00, 0x02, 0x00, 0x813, 6);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Zpx_Wrap()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl $a0, X
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b00000010;
                e.X = 0x72;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x16, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000100, emulator.Memory[0x12]);

        emulator.AssertState(0x00, 0x72, 0x00, 0x813, 6);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Zpx_CarrySet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl $10, X
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b00000010;
                e.Carry = true;
                e.X = 2;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x16, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000100, emulator.Memory[0x12]);

        emulator.AssertState(0x00, 0x02, 0x00, 0x813, 6);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Zpx_SetCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl $10, X
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0b10000010;
                e.Carry = false;
                e.X = 2;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x16, emulator.Memory[0x810]);

        // emulation
        Assert.AreEqual(0b00000100, emulator.Memory[0x12]);

        emulator.AssertState(0x00, 0x02, 0x00, 0x813, 6);
        emulator.AssertFlags(false, false, false, true);
    }

    [TestMethod]
    public async Task Readonly_Abs()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                asl $c000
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
                asl $c000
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
                asl $c000, x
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
                asl $c000, x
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