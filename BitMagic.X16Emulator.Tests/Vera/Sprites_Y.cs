using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Vera;

[TestClass]
public class Sprite_Y
{
    [TestMethod]
    public async Task SetY_0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc04;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Y = 0xff, Height = 8, Width = 8 }, emulator.Sprites[0]);
    }

    [TestMethod]
    public async Task SetY_1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc0c;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Y = 0xff, Height = 8, Width = 8 }, emulator.Sprites[1]);
    }

    [TestMethod]
    public async Task SetY_127()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fffc;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Y = 0xff, Height = 8, Width = 8 }, emulator.Sprites[127]);
    }

    [TestMethod]
    public async Task SetY_High_0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc05;
                e.A = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Y = 0x100, Height = 8, Width = 8 }, emulator.Sprites[0]);
    }

    [TestMethod]
    public async Task SetY_High_1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc0d;
                e.A = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Y = 0x100, Height = 8, Width = 8 }, emulator.Sprites[1]);
    }

    [TestMethod]
    public async Task SetY_High_127()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fffd;
                e.A = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Y = 0x100, Height = 8, Width = 8 }, emulator.Sprites[127]);
    }


    [TestMethod]
    public async Task SetY_High_0_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc05;
                e.A = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        // 
        Assert.AreEqual(new Sprite() { Y = 0xfffffe00, Height = 8, Width = 8 }, emulator.Sprites[0]);
    }

    [TestMethod]
    public async Task SetY_High_1_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc0d;
                e.A = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Y = 0xfffffe00, Height = 8, Width = 8 }, emulator.Sprites[1]);
    }

    [TestMethod]
    public async Task SetY_High_127_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fffd;
                e.A = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Y = 0xfffffe00, Height = 8, Width = 8 }, emulator.Sprites[127]);
    }

    [TestMethod]
    public async Task SetY_High_Clip_0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc05;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Y = 0xffffff00, Height = 8, Width = 8 }, emulator.Sprites[0]);
    }

    [TestMethod]
    public async Task SetY_High_Clip_1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc0d;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Y = 0xffffff00, Height = 8, Width = 8 }, emulator.Sprites[1]);
    }

    [TestMethod]
    public async Task SetY_High_Clip_127()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fffd;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Y = 0xffffff00, Height = 8, Width = 8 }, emulator.Sprites[127]);
    }

    [TestMethod]
    public async Task SetY_High_LowSet_0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc05;
                e.A = 0x03;
                e.Sprites[0].Y = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Y = 0xffffffff, Height = 8, Width = 8 }, emulator.Sprites[0]);
    }

    [TestMethod]
    public async Task SetY_High_LowSet_1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc0d;
                e.A = 0x03;
                e.Sprites[1].Y = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Y = 0xffffffff, Height = 8, Width = 8 }, emulator.Sprites[1]);
    }

    [TestMethod]
    public async Task SetY_High_LowSet_127()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fffd;
                e.A = 0x03;
                e.Sprites[127].Y = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Y = 0xffffffff, Height = 8, Width = 8 }, emulator.Sprites[127]);
    }

    [TestMethod]
    public async Task SetY_Low_HighSet_0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc04;
                e.A = 0xff;
                e.Sprites[0].Y = 0x300;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Y = 0x3ff, Height = 8, Width = 8 }, emulator.Sprites[0]);
    }

    [TestMethod]
    public async Task SetY_Low_HighSet_1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc0c;
                e.A = 0xff;
                e.Sprites[1].Y = 0x300;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Y = 0x3ff, Height = 8, Width = 8 }, emulator.Sprites[1]);
    }

    [TestMethod]
    public async Task SetY_Low_HighSet_127()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fffc;
                e.A = 0xff;
                e.Sprites[127].Y = 0x300;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Y = 0x3ff, Height = 8, Width = 8 }, emulator.Sprites[127]);
    }
}
