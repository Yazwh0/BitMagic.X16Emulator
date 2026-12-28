using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Vera;

[TestClass]
public class Sprites
{
    [TestMethod]
    public async Task SetAddress_0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc00;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Address = 0x1fe0, Width = 8, Height = 8 }, emulator.Sprites[0]);
    }

    [TestMethod]
    public async Task SetAddress_1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc08;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Address = 0x1fe0, Width = 8, Height = 8 }, emulator.Sprites[1]);
    }

    [TestMethod]
    public async Task SetAddress_127()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fff8;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Address = 0x1fe0, Width = 8, Height = 8 }, emulator.Sprites[127]);
    }

    [TestMethod]
    public async Task SetAddress_High_0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc01;
                e.A = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Address = 0x1e000, Width = 8, Height = 8 }, emulator.Sprites[0]);
    }

    [TestMethod]
    public async Task SetAddress_High_1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc09;
                e.A = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Address = 0x1e000, Width = 8, Height = 8 }, emulator.Sprites[1]);
    }

    [TestMethod]
    public async Task SetAddress_High_127()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fff9;
                e.A = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Address = 0x1e000, Width = 8, Height = 8 }, emulator.Sprites[127]);
    }

    [TestMethod]
    public async Task SetAddress_High_Clip_0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc01;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Address = 0x1e000, Mode = 0x40, Width = 8, Height = 8 }, emulator.Sprites[0]);
    }

    [TestMethod]
    public async Task SetAddress_High_Clip_1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc09;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Address = 0x1e000, Mode = 0x40, Width = 8, Height = 8 }, emulator.Sprites[1]);
    }

    [TestMethod]
    public async Task SetAddress_High_Clip_127()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fff9;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Address = 0x1e000, Mode = 0x40, Width = 8, Height = 8 }, emulator.Sprites[127]);
    }

    [TestMethod]
    public async Task SetAddress_High_LowSet_0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc01;
                e.A = 0x0f;
                e.Sprites[0].Address = 0x1fe0;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Address = 0x1ffe0, Width = 8, Height = 8 }, emulator.Sprites[0]);
    }

    [TestMethod]
    public async Task SetAddress_High_LowSet_1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc09;
                e.A = 0x0f;
                e.Sprites[1].Address = 0x1fe0;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Address = 0x1ffe0, Width = 8, Height = 8 }, emulator.Sprites[1]);
    }

    [TestMethod]
    public async Task SetAddress_High_LowSet_127()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fff9;
                e.A = 0x0f;
                e.Sprites[127].Address = 0x1fe0;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Address = 0x1ffe0, Width = 8, Height = 8 }, emulator.Sprites[127]);
    }

    [TestMethod]
    public async Task SetAddress_Low_HighSet_0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc00;
                e.A = 0xff;
                e.Sprites[0].Address = 0x1e000;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Address = 0x1ffe0, Width = 8, Height = 8 }, emulator.Sprites[0]);
    }

    [TestMethod]
    public async Task SetAddress_Low_HighSet_1()
    {
        
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc08;
                e.A = 0xff;
                e.Sprites[1].Address = 0x1e000;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Address = 0x1ffe0, Width = 8, Height = 8 }, emulator.Sprites[1]);
    }

    [TestMethod]
    public async Task SetAddress_Low_HighSet_127()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fff8;
                e.A = 0xff;
                e.Sprites[127].Address = 0x1e000;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Address = 0x1ffe0, Width = 8, Height = 8 }, emulator.Sprites[127]);
    }


    [TestMethod]
    public async Task SetAddress_High_Mode_0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc01;
                e.A = 0x80;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Mode = 0x40, Width = 8, Height = 8 }, emulator.Sprites[0]);
    }

    [TestMethod]
    public async Task SetAddress_High_Mode_1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc09;
                e.A = 0x80;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Mode = 0x40, Width = 8, Height = 8 }, emulator.Sprites[1]);
    }

    [TestMethod]
    public async Task SetAddress_High_Mode_127()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fff9;
                e.A = 0x80;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Mode = 0x40, Width = 8, Height = 8 }, emulator.Sprites[127]);
    }
}