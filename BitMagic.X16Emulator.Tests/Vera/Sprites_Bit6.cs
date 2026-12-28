using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Vera;

[TestClass]
public class Sprites_Bit6
{
    [TestMethod]
    public async Task SetFlip_Mode_0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc00 + 6;
                e.A = 0x03;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Mode = 0x03, Width = 8, Height = 8 }, emulator.Sprites[0]);
    }

    [TestMethod]
    public async Task SetFlip_Mode_1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc08 + 6;
                e.A = 0x03;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Mode = 0x03, Width = 8, Height = 8 }, emulator.Sprites[1]);
    }

    [TestMethod]
    public async Task SetFlip_Mode_127()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fff8 + 6;
                e.A = 0x03;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Mode = 0x03, Width = 8, Height = 8 }, emulator.Sprites[127]);
    }

    [TestMethod]
    public async Task SetFlip_ExistingMode_0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc00 + 6;
                e.A = 0x03;
                e.Sprites[0].Mode = 0x7c;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Mode = 0x7f, Width = 8, Height = 8 }, emulator.Sprites[0]);
    }

    [TestMethod]
    public async Task SetFlip_ExistingMode_1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc08 + 6;
                e.A = 0x03;
                e.Sprites[1].Mode = 0x7c;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Mode = 0x7f, Width = 8, Height = 8 }, emulator.Sprites[1]);
    }

    [TestMethod]
    public async Task SetFlip_ExistingMode_127()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fff8 + 6;
                e.A = 0x03;
                e.Sprites[127].Mode = 0x7c;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Mode = 0x7f, Width = 8, Height = 8 }, emulator.Sprites[127]);
    }

    [TestMethod]
    public async Task SetDepth_0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc00 + 6;
                e.A = 0x0c;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Depth = 0x03, Width = 8, Height = 8 }, emulator.Sprites[0]);
    }

    [TestMethod]
    public async Task SetDepth_1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc08 + 6;
                e.A = 0x0c;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Depth = 0x03, Width = 8, Height = 8 }, emulator.Sprites[1]);
    }

    [TestMethod]
    public async Task SetDepth_127()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fff8 + 6;
                e.A = 0x0c;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { Depth = 0x03, Width = 8, Height = 8 }, emulator.Sprites[127]);
    }

    [TestMethod]
    public async Task SetCollisionMask_0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc00 + 6;
                e.A = 0xf0;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { CollisionMask = 0x0f, Width = 8, Height = 8 }, emulator.Sprites[0]);
    }

    [TestMethod]
    public async Task SetCollisionMask_1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fc08 + 6;
                e.A = 0xf0;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { CollisionMask = 0x0f, Width = 8, Height = 8 }, emulator.Sprites[1]);
    }

    [TestMethod]
    public async Task SetCollisionMask_127()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fff8 + 6;
                e.A = 0xf0;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Sprite() { CollisionMask = 0x0f, Width = 8, Height = 8 }, emulator.Sprites[127]);
    }
}