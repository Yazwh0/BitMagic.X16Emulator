using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Vera;

[TestClass]
public class Sprite_X
{
    [TestMethod]
    public async Task SetX_0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc02;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { X = 0xff, Height = 8, Width = 8 }, emulator.Sprites[0]);
    }

    [TestMethod]
    public async Task SetX_1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc0a;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { X = 0xff, Height = 8, Width = 8 }, emulator.Sprites[1]);
    }

    [TestMethod]
    public async Task SetX_127()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fffa;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { X = 0xff, Height = 8, Width = 8 }, emulator.Sprites[127]);
    }

    [TestMethod]
    public async Task SetX_High_0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc03;
                e.A = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { X = 0x100, Height = 8, Width = 8 }, emulator.Sprites[0]);
    }

    [TestMethod]
    public async Task SetX_High_1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc0b;
                e.A = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { X = 0x100, Height = 8, Width = 8 }, emulator.Sprites[1]);
    }

    [TestMethod]
    public async Task SetX_High_127()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fffb;
                e.A = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { X = 0x100, Height = 8, Width = 8 }, emulator.Sprites[127]);
    }

    [TestMethod]
    public async Task SetX_Higher_0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc03;
                e.A = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { X = 0x200, Height = 8, Width = 8 }, emulator.Sprites[0]);
    }

    [TestMethod]
    public async Task SetX_Higher_1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc0b;
                e.A = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { X = 0x200, Height = 8, Width = 8 }, emulator.Sprites[1]);
    }

    [TestMethod]
    public async Task SetX_Negative_127()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fffb;
                e.A = 0x03;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { X = 0xffffff00, Height = 8, Width = 8 }, emulator.Sprites[127]);
    }


    [TestMethod]
    public async Task SetX_Negative_0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc03;
                e.A = 0x03;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { X = 0xffffff00, Height = 8, Width = 8 }, emulator.Sprites[0]);
    }

    [TestMethod]
    public async Task SetX_Negative_1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc0b;
                e.A = 0x03;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { X = 0xffffff00, Height = 8, Width = 8 }, emulator.Sprites[1]);
    }

    [TestMethod]
    public async Task SetX_Higher_127()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fffb;
                e.A = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { X = 0x200, Height = 8, Width = 8 }, emulator.Sprites[127]);
    }
    [TestMethod]
    public async Task SetX_High_Clip_0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc03;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { X = 0xffffff00, Height = 8, Width = 8 }, emulator.Sprites[0]);
    }

    [TestMethod]
    public async Task SetX_High_Clip_1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc0b;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { X = 0xffffff00, Height = 8, Width = 8 }, emulator.Sprites[1]);
    }

    [TestMethod]
    public async Task SetX_High_Clip_127()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fffb;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { X = 0xffffff00, Height = 8, Width = 8 }, emulator.Sprites[127]);
    }

    [TestMethod]
    public async Task SetX_High_LowSet_0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc03;
                e.A = 0x03;
                e.Sprites[0].X = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { X = 0xffffffff, Height = 8, Width = 8 }, emulator.Sprites[0]);
    }

    [TestMethod]
    public async Task SetX_High_LowSet_1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc0b;
                e.A = 0x03;
                e.Sprites[1].X = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { X = 0xffffffff, Height = 8, Width = 8 }, emulator.Sprites[1]);
    }

    [TestMethod]
    public async Task SetX_High_LowSet_127()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fffb;
                e.A = 0x03;
                e.Sprites[127].X = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { X = 0xffffffff, Height = 8, Width = 8 }, emulator.Sprites[127]);
    }

    [TestMethod]
    public async Task SetX_Low_HighSet_0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc02;
                e.A = 0xff;
                e.Sprites[0].X = 0x300;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { X = 0x3ff, Height = 8, Width = 8 }, emulator.Sprites[0]);
    }

    [TestMethod]
    public async Task SetX_Low_HighSet_1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc0a;
                e.A = 0xff;
                e.Sprites[1].X = 0x300;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { X = 0x3ff, Height = 8, Width = 8 }, emulator.Sprites[1]);
    }

    [TestMethod]
    public async Task SetX_Low_HighSet_127()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fffa;
                e.A = 0xff;
                e.Sprites[127].X = 0x300;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { X = 0x3ff, Height = 8, Width = 8 }, emulator.Sprites[127]);
    }

}
