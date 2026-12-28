using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class INC
{
    [TestMethod]
    public async Task A()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inc
                stp")
            .Setup(e => e.A = 2)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x1a, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x03, 0x00, 0x00, 0x812, 2);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task A_PreserveFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inc
                stp")
            .Setup(e =>
            {
                e.A = 2;
                e.InterruptDisable = true;
                e.Carry = true;
                e.Overflow = true;
                e.Decimal = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertFlags(false, false, true, true, true, true);
    }

    [TestMethod]
    public async Task A_ToZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inc
                stp")
            .Setup(e => e.A = 0xff)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x1a, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 2);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task A_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inc
                stp")
            .Setup(e => e.A = 0xa0)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x1a, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0xa1, 0x00, 0x00, 0x812, 2);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task Abs()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inc $1234
                stp")
            .Setup(e => e.Memory[0x1234] = 0x02)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xee, emulator.Memory[0x810]);
        Assert.AreEqual(0x34, emulator.Memory[0x811]);
        Assert.AreEqual(0x12, emulator.Memory[0x812]);

        // emulation
        Assert.AreEqual(0x03, emulator.Memory[0x1234]);
        emulator.AssertState(0x00, 0x00, 0x00, 0x814, 6);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Abs_RomToRam()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $c000")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0x02;

                e.RomBank[0x0000] = 0xee;
                e.RomBank[0x0001] = 0x34;
                e.RomBank[0x0002] = 0x12;
                e.RomBank[0x0003] = 0xdb;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x03, emulator.Memory[0x1234]);
        emulator.AssertState(0x00, 0x00, 0x00, 0xc004);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Abs_RomToBRam()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $c000")
            .Setup(e =>
            {
                e.RamBank[0x0234] = 0x02;

                e.RomBank[0x0000] = 0xee;
                e.RomBank[0x0001] = 0x34;
                e.RomBank[0x0002] = 0xa2;
                e.RomBank[0x0003] = 0xdb;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x03, emulator.RamBank[0x0234]);
        emulator.AssertState(0x00, 0x00, 0x00, 0xc004);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Abs_PreserveFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inc $1234
                stp")
            .Setup(e =>
            {
                e.A = 2;
                e.InterruptDisable = true;
                e.Carry = true;
                e.Overflow = true;
                e.Decimal = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertFlags(false, false, true, true, true, true);
    }

    [TestMethod]
    public async Task Abs_ToZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inc $1234
                stp")
            .Setup(e => e.Memory[0x1234] = 0xff)
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x00, emulator.Memory[0x1234]);
        emulator.AssertState(0x00, 0x00, 0x00, 0x814, 6);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Abs_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inc $1234
                stp")
            .Setup(e => e.Memory[0x1234] = 0xa0)
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0xa1, emulator.Memory[0x1234]);
        emulator.AssertState(0x00, 0x00, 0x00, 0x814, 6);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task AbsX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inc $1230, x
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0x02;
                e.X = 4;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xfe, emulator.Memory[0x810]);
        Assert.AreEqual(0x30, emulator.Memory[0x811]);
        Assert.AreEqual(0x12, emulator.Memory[0x812]);

        // emulation
        Assert.AreEqual(0x03, emulator.Memory[0x1234]);
        emulator.AssertState(0x00, 0x04, 0x00, 0x814, 7);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task AbsX_PreserveFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inc $1230, x
                stp")
            .Setup(e =>
            {
                e.A = 2;
                e.X = 4;
                e.InterruptDisable = true;
                e.Carry = true;
                e.Overflow = true;
                e.Decimal = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertFlags(false, false, true, true, true, true);
    }

    [TestMethod]
    public async Task AbsX_ToZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inc $1230, x
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0xff;
                e.X = 4;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x00, emulator.Memory[0x1234]);
        emulator.AssertState(0x00, 0x04, 0x00, 0x814, 7);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task AbsX_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inc $1230, x
                stp")
            .Setup(e =>
            {
                e.Memory[0x1234] = 0xa0;
                e.X = 4;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0xa1, emulator.Memory[0x1234]);
        emulator.AssertState(0x00, 0x04, 0x00, 0x814, 7);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task Zp()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inc $12
                stp")
            .Setup(e => e.Memory[0x12] = 0x02)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xe6, emulator.Memory[0x810]);
        Assert.AreEqual(0x12, emulator.Memory[0x811]);

        // emulation
        Assert.AreEqual(0x03, emulator.Memory[0x12]);
        emulator.AssertState(0x00, 0x00, 0x00, 0x813, 5);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Zp_PreserveFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inc $12
                stp")
            .Setup(e =>
            {
                e.A = 2;
                e.InterruptDisable = true;
                e.Carry = true;
                e.Overflow = true;
                e.Decimal = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertFlags(false, false, true, true, true, true);
    }

    [TestMethod]
    public async Task Zp_ToZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inc $12
                stp")
            .Setup(e => e.Memory[0x12] = 0xff)
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x00, emulator.Memory[0x12]);
        emulator.AssertState(0x00, 0x00, 0x00, 0x813, 5);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Zp_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inc $12
                stp")
            .Setup(e => e.Memory[0x12] = 0xa0)
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0xa1, emulator.Memory[0x12]);
        emulator.AssertState(0x00, 0x00, 0x00, 0x813, 5);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task ZpX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inc $10,x
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0x02;
                e.X = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xf6, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        Assert.AreEqual(0x03, emulator.Memory[0x12]);
        emulator.AssertState(0x00, 0x02, 0x00, 0x813, 6);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task ZpX_PreserveFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inc $10,x
                stp")
            .Setup(e =>
            {
                e.X = 0x02;
                e.InterruptDisable = true;
                e.Carry = true;
                e.Overflow = true;
                e.Decimal = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertFlags(false, false, true, true, true, true);
    }

    [TestMethod]
    public async Task ZpX_ToZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inc $10,x
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0xff;
                e.X = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x00, emulator.Memory[0x12]);
        emulator.AssertState(0x00, 0x02, 0x00, 0x813, 6);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task ZpX_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inc $10,x
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0xa0;
                e.X = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0xa1, emulator.Memory[0x12]);
        emulator.AssertState(0x00, 0x02, 0x00, 0x813, 6);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task ReadOnly_Abs()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inc $c000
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
                inc $c000, x
                stp")
            .Setup(e =>
            {
                e.RomBank[0x0002] = 0x10;
                e.X = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x10, emulator.RomBank[0x0002]);
    }
}
