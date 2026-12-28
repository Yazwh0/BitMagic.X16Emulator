using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Vera;

[TestClass]
public class Palette
{
    [TestMethod]
    public async Task SetPallete0_R()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fa01;
                e.A = 0xf;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Common.PixelRgba(0xff, 0x00, 0x00), emulator.Palette[0]);
    }

    [TestMethod]
    public async Task SetPallete0_G()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fa00;
                e.A = 0xf0;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Common.PixelRgba(0x00, 0xff, 0x00), emulator.Palette[0]);
    }

    [TestMethod]
    public async Task SetPallete0_B()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fa00;
                e.A = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Common.PixelRgba(0x00, 0x00, 0xff), emulator.Palette[0]);
    }

    [TestMethod]
    public async Task SetPallete1_R()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fa03;

                e.A = 0xd;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Common.PixelRgba(0xdd, 0xff, 0xff), emulator.Palette[1]);
    }

    [TestMethod]
    public async Task SetPallete1_G()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fa02;
                e.A = 0xd0;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Common.PixelRgba(0xff, 0xdd, 0x00), emulator.Palette[1]);
    }

    [TestMethod]
    public async Task SetPallete1_B()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fa02;
                e.A = 0x0d;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Common.PixelRgba(0xff, 0x00, 0xdd), emulator.Palette[1]);
    }

    [TestMethod]
    public async Task SetPallete255_R()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fbff;

                e.A = 0x8;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Common.PixelRgba(0x88, 0x00, 0xbb), emulator.Palette[255]);
    }

    [TestMethod]
    public async Task SetPallete255_G()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fbfe;
                e.A = 0x80;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Common.PixelRgba(0xff, 0x88, 0x00), emulator.Palette[255]);
    }

    [TestMethod]
    public async Task SetPallete255_B()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fbfe;
                e.A = 0x08;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Common.PixelRgba(0xff, 0x00, 0x88), emulator.Palette[255]);
    }

    [TestMethod]
    public async Task SetPallete0_R_Data1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 0;
                e.Vera.Data1_Address = 0x1fa01;
                e.A = 0xf;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Common.PixelRgba(0xff, 0x00, 0x00), emulator.Palette[0]);
    }

    [TestMethod]
    public async Task SetPallete0_G_Data1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 0;
                e.Vera.Data1_Address = 0x1fa00;
                e.A = 0xf0;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Common.PixelRgba(0x00, 0xff, 0x00), emulator.Palette[0]);
    }

    [TestMethod]
    public async Task SetPallete0_B_Data1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 0;
                e.Vera.Data1_Address = 0x1fa00;
                e.A = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Common.PixelRgba(0x00, 0x00, 0xff), emulator.Palette[0]);
    }

    [TestMethod]
    public async Task SetPallete1_R_Data1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 0;
                e.Vera.Data1_Address = 0x1fa03;

                e.A = 0xd;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Common.PixelRgba(0xdd, 0xff, 0xff), emulator.Palette[1]);
    }

    [TestMethod]
    public async Task SetPallete1_G_Data1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 0;
                e.Vera.Data1_Address = 0x1fa02;
                e.A = 0xd0;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Common.PixelRgba(0xff, 0xdd, 0x00), emulator.Palette[1]);
    }

    [TestMethod]
    public async Task SetPallete1_B_Data1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 0;
                e.Vera.Data1_Address = 0x1fa02;
                e.A = 0x0d;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Common.PixelRgba(0xff, 0x00, 0xdd), emulator.Palette[1]);
    }

    [TestMethod]
    public async Task SetPallete255_R_Data1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 0;
                e.Vera.Data1_Address = 0x1fbff;

                e.A = 0x8;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Common.PixelRgba(0x88, 0x00, 0xbb), emulator.Palette[255]);
    }

    [TestMethod]
    public async Task SetPallete255_G_Data1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 0;
                e.Vera.Data1_Address = 0x1fbfe;
                e.A = 0x80;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Common.PixelRgba(0xff, 0x88, 0x00), emulator.Palette[255]);
    }

    [TestMethod]
    public async Task SetPallete255_B_Data1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 0;
                e.Vera.Data1_Address = 0x1fbfe;
                e.A = 0x08;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Common.PixelRgba(0xff, 0x00, 0x88), emulator.Palette[255]);
    }
}