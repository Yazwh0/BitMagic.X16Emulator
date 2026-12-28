using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class CMP
{
    [TestMethod]
    public async Task Imm_Equal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp #$10
                stp")
            .Setup(e => e.A = 0x10)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xc9, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x10, 0x00, 0x00, 0x813, 2);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task Imm_LessThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp #$20
                stp")
            .Setup(e => e.A = 0x10)
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x10, 0x00, 0x00, 0x813, 2);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task Imm_GreaterThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp #$05
                stp")
            .Setup(e => e.A = 0x10)
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x10, 0x00, 0x00, 0x813, 2);
        emulator.AssertFlags(false, false, false, true);
    }

    [TestMethod]
    public async Task Abs_Equal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Memory[0x1234] = 0x10;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xcd, emulator.Memory[0x810]);
        Assert.AreEqual(0x34, emulator.Memory[0x811]);
        Assert.AreEqual(0x12, emulator.Memory[0x812]);

        // emulation
        emulator.AssertState(0x10, 0x00, 0x00, 0x814, 4);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task Abs_LessThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Memory[0x1234] = 0x20;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x10, 0x00, 0x00, 0x814, 4);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task Abs_GreaterThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Memory[0x1234] = 0x05;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x10, 0x00, 0x00, 0x814, 4);
        emulator.AssertFlags(false, false, false, true);
    }

    [TestMethod]
    public async Task AbsX_Equal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $1230,x
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.X = 0x04;
                e.Memory[0x1234] = 0x10;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xdd, emulator.Memory[0x810]);
        Assert.AreEqual(0x30, emulator.Memory[0x811]);
        Assert.AreEqual(0x12, emulator.Memory[0x812]);

        // emulation
        emulator.AssertState(0x10, 0x04, 0x00, 0x814, 4);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task AbsX_EqualPagePentalty()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $11f0,x
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.X = 0x44;
                e.Memory[0x1234] = 0x10;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x10, 0x44, 0x00, 0x814, 5);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task AbsX_LessThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $1230,x
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.X = 0x04;
                e.Memory[0x1234] = 0x20;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x10, 0x04, 0x00, 0x814, 4);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task AbsX_GreaterThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $1230,x
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.X = 0x04;
                e.Memory[0x1234] = 0x05;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x10, 0x04, 0x00, 0x814, 4);
        emulator.AssertFlags(false, false, false, true);
    }

    [TestMethod]
    public async Task AbsY_Equal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $1230,y
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Y = 0x04;
                e.Memory[0x1234] = 0x10;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xd9, emulator.Memory[0x810]);
        Assert.AreEqual(0x30, emulator.Memory[0x811]);
        Assert.AreEqual(0x12, emulator.Memory[0x812]);

        // emulation
        emulator.AssertState(0x10, 0x00, 0x04, 0x814, 4);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task AbsY_EqualPagePentalty()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $11f0,y
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Y = 0x44;
                e.Memory[0x1234] = 0x10;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x10, 0x00, 0x44, 0x814, 5);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task AbsY_LessThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $1230,y
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Y = 0x04;
                e.Memory[0x1234] = 0x20;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x10, 0x00, 0x04, 0x814, 4);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task AbsY_GreaterThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $1230,y
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Y = 0x04;
                e.Memory[0x1234] = 0x05;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x10, 0x00, 0x04, 0x814, 4);
        emulator.AssertFlags(false, false, false, true);
    }

    [TestMethod]
    public async Task Zp_Equal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $12
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Memory[0x12] = 0x10;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xc5, emulator.Memory[0x810]);
        Assert.AreEqual(0x12, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x10, 0x00, 0x00, 0x813, 3);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task Zp_LessThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $12
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Memory[0x12] = 0x20;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x10, 0x00, 0x00, 0x813, 3);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task Zp_GreaterThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $12
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Memory[0x12] = 0x05;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x10, 0x00, 0x00, 0x813, 3);
        emulator.AssertFlags(false, false, false, true);
    }

    [TestMethod]
    public async Task ZpX_Equal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $10, x
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Memory[0x12] = 0x10;
                e.X = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xd5, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x10, 0x02, 0x00, 0x813, 4);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task ZpX_LessThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $10, x
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Memory[0x12] = 0x20;
                e.X = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x10, 0x02, 0x00, 0x813, 4);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task ZpX_GreaterThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp $10, x
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.X = 0x02;
                e.Memory[0x12] = 0x05;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x10, 0x02, 0x00, 0x813, 4);
        emulator.AssertFlags(false, false, false, true);
    }

    [TestMethod]
    public async Task Ind_Equal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp ($12)
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Memory[0x1234] = 0x10;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xd2, emulator.Memory[0x810]);
        Assert.AreEqual(0x12, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x10, 0x00, 0x00, 0x813, 5);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task Ind_LessThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp ($12)
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Memory[0x1234] = 0x20;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x10, 0x00, 0x00, 0x813, 5);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task Ind_GreaterThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp ($12)
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Memory[0x1234] = 0x05;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x10, 0x00, 0x00, 0x813, 5);
        emulator.AssertFlags(false, false, false, true);
    }

    [TestMethod]
    public async Task IndX_Equal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp ($10,x)
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.X = 0x02;
                e.Memory[0x1234] = 0x10;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xc1, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x10, 0x02, 0x00, 0x813, 6);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task IndX_LessThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp ($10,x)
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.X = 0x02;
                e.Memory[0x1234] = 0x20;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x10, 0x02, 0x00, 0x813, 6);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task IndX_GreaterThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp ($10,x)
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.X = 0x02;
                e.Memory[0x1234] = 0x05;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x10, 0x02, 0x00, 0x813, 6);
        emulator.AssertFlags(false, false, false, true);
    }

    [TestMethod]
    public async Task IndY_Equal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp ($12),y
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Y = 0x04;
                e.Memory[0x1234] = 0x10;
                e.Memory[0x12] = 0x30;
                e.Memory[0x13] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xd1, emulator.Memory[0x810]);
        Assert.AreEqual(0x12, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x10, 0x00, 0x04, 0x813, 5);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task IndY_EqualPagePentalty()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp ($12),y
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Y = 0x44;
                e.Memory[0x1234] = 0x10;
                e.Memory[0x12] = 0xf0;
                e.Memory[0x13] = 0x11;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xd1, emulator.Memory[0x810]);
        Assert.AreEqual(0x12, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x10, 0x00, 0x44, 0x813, 6);
        emulator.AssertFlags(true, false, false, true);
    }

    [TestMethod]
    public async Task IndY_LessThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp ($12),y
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Y = 0x04;
                e.Memory[0x1234] = 0x20;
                e.Memory[0x12] = 0x30;
                e.Memory[0x13] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x10, 0x00, 0x04, 0x813, 5);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task IndY_GreaterThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cmp ($12),y
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Y = 0x04;
                e.Memory[0x1234] = 0x05;
                e.Memory[0x12] = 0x30;
                e.Memory[0x13] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x10, 0x00, 0x04, 0x813, 5);
        emulator.AssertFlags(false, false, false, true);
    }
}