using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Vera;

[TestClass]
public class Vera_Initialise
{

    [TestMethod]
    public async Task Data()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 1;
                e.Vera.Data0_Address = 0x0000;

                e.Vera.Data1_Step = 2;
                e.Vera.Data1_Address = 0x0001;

                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0xee, emulator.Memory[0x9F23]);

        Assert.AreEqual(0x00, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x10, emulator.Memory[0x9F22]);

        Assert.AreEqual(0x00000, emulator.Vera.Data0_Address);
        Assert.AreEqual(0x01, emulator.Vera.Data0_Step);

        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);
        Assert.AreEqual(0x00001, emulator.Vera.Data1_Address);
        Assert.AreEqual(0x02, emulator.Vera.Data1_Step);
    }

    [TestMethod]
    public async Task Data_HighAddress()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 1;
                e.Vera.Data0_Address = 0x12345;

                e.Vera.Data1_Step = 2;
                e.Vera.Data1_Address = 0x1ffff;

                e.Vera.Vram[0x12345] = 0xee;
                e.Vera.Vram[0x1ffff] = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0xee, emulator.Memory[0x9F23]);

        Assert.AreEqual(0x45, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x23, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x11, emulator.Memory[0x9F22]);

        Assert.AreEqual(0x12345, emulator.Vera.Data0_Address);
        Assert.AreEqual(0x01, emulator.Vera.Data0_Step);

        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);
        Assert.AreEqual(0x1ffff, emulator.Vera.Data1_Address);
        Assert.AreEqual(0x02, emulator.Vera.Data1_Step);
    }


    [TestMethod]
    public async Task CtrlSet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Vera.AddrSel = true)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x01, emulator.Memory[0x9F25]);
    }

    [TestMethod]
    public async Task CtrlNotSet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Vera.AddrSel = false)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x00, emulator.Memory[0x9F25]);
    }

    [TestMethod]
    public async Task DcSelSet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Vera.DcSel = 1)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x02, emulator.Memory[0x9F25]);
    }

    [TestMethod]
    public async Task DcSelNotSet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Vera.DcSel = 0)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x00, emulator.Memory[0x9F25]);
    }

    [TestMethod]
    public async Task CrtlDcSelSet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.DcSel = 1;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x03, emulator.Memory[0x9F25]);
    }

    [TestMethod]
    public async Task DcSel0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.DcSel = 0;
                e.Vera.Dc_HScale = 0x010000; // 1:1
                e.Vera.Dc_VScale = 0x010000;
                e.Vera.Dc_Border = 0x03;
                e.Vera.Dc_HStart = 0x04;
                e.Vera.Dc_HStop = 0x05;
                e.Vera.Dc_VStart = 0x06;
                e.Vera.Dc_VStop = 0x07;
                e.Vera.VideoOutput = 0;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x00, emulator.Memory[0x9F29]);
        Assert.AreEqual(0x80, emulator.Memory[0x9F2A]);
        Assert.AreEqual(0x80, emulator.Memory[0x9F2B]);
        Assert.AreEqual(0x03, emulator.Memory[0x9F2C]);
    }

    [TestMethod]
    public async Task DcSel1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.DcSel = 1;
                e.Vera.Dc_HScale = 0x010000; // not real values
                e.Vera.Dc_VScale = 0x010000;
                e.Vera.Dc_Border = 0x03;
                e.Vera.Dc_HStart = 0x44;
                e.Vera.Dc_HStop = 0x55;
                e.Vera.Dc_VStart = 0x66;
                e.Vera.Dc_VStop = 0x77;
                e.Vera.VideoOutput = 0;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x11, emulator.Memory[0x9F29]);
        Assert.AreEqual(0x15, emulator.Memory[0x9F2A]);
        Assert.AreEqual(0x33, emulator.Memory[0x9F2B]);
        Assert.AreEqual(0x3b, emulator.Memory[0x9F2C]);
    }

    [TestMethod]
    public async Task DCVideo_SpriteEnable()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.DcSel = 0;
                e.Vera.SpriteEnable = true;
                e.Vera.VideoOutput = 0;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0b01000000, emulator.Memory[0x9F29]);
    }
    [TestMethod]
    public async Task DCVideo_Layer1Enable()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.DcSel = 0;
                e.Vera.Layer1Enable = true;
                e.Vera.VideoOutput = 0;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0b00100000, emulator.Memory[0x9F29]);
    }

    [TestMethod]
    public async Task DCVideo_Layer0Enable()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.DcSel = 0;
                e.Vera.Layer0Enable = true;
                e.Vera.VideoOutput = 0;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0b00010000, emulator.Memory[0x9F29]);
    }

    [TestMethod]
    public async Task DCVideo_AllEnable()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.DcSel = 0;
                e.Vera.Layer0Enable = true;
                e.Vera.Layer1Enable = true;
                e.Vera.SpriteEnable = true;
                e.Vera.VideoOutput = 0;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0b01110000, emulator.Memory[0x9F29]);
    }

    [TestMethod]
    public async Task Layer0_Config_Height()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Vera.Layer0_MapHeight = 0x3)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0b11000000, emulator.Memory[0x9f2d]);
    }

    [TestMethod]
    public async Task Layer0_Config_Width()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Vera.Layer0_MapWidth = 0x3)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0b00110000, emulator.Memory[0x9f2d]);
    }

    [TestMethod]
    public async Task Layer0_Config_YShift_W0_H0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.Layer0_MapWidth = 0x0;
                e.Vera.Layer0_TileHeight = 0x0;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(5, emulator.Vera.Layer0_Map_HShift);
        Assert.AreEqual(5, emulator.Vera.Layer0_Map_VShift);
        Assert.AreEqual(3, emulator.Vera.Layer0_Tile_HShift);
        Assert.AreEqual(3, emulator.Vera.Layer0_Tile_VShift);
    }

    [TestMethod]
    public async Task Layer0_Config_YShift_W1_H0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.Layer0_MapWidth = 0x1;
                e.Vera.Layer0_TileHeight = 0x0;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(6, emulator.Vera.Layer0_Map_HShift);
        Assert.AreEqual(5, emulator.Vera.Layer0_Map_VShift);
        Assert.AreEqual(3, emulator.Vera.Layer0_Tile_HShift);
        Assert.AreEqual(3, emulator.Vera.Layer0_Tile_VShift);
    }

    [TestMethod]
    public async Task Layer0_Config_YShift_W2_H0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.Layer0_MapWidth = 0x2;
                e.Vera.Layer0_TileHeight = 0x0;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(7, emulator.Vera.Layer0_Map_HShift);
        Assert.AreEqual(5, emulator.Vera.Layer0_Map_VShift);
        Assert.AreEqual(3, emulator.Vera.Layer0_Tile_HShift);
        Assert.AreEqual(3, emulator.Vera.Layer0_Tile_VShift);
    }

    [TestMethod]
    public async Task Layer0_Config_YShift_W3_H0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.Layer0_MapWidth = 0x3;
                e.Vera.Layer0_TileHeight = 0x0;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(8, emulator.Vera.Layer0_Map_HShift);
        Assert.AreEqual(5, emulator.Vera.Layer0_Map_VShift);
        Assert.AreEqual(3, emulator.Vera.Layer0_Tile_HShift);
        Assert.AreEqual(3, emulator.Vera.Layer0_Tile_VShift);
    }

    [TestMethod]
    public async Task Layer0_Config_YShift_W0_H1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.Layer0_MapWidth = 0x0;
                e.Vera.Layer0_TileHeight = 0x1;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(5, emulator.Vera.Layer0_Map_HShift);
        Assert.AreEqual(5, emulator.Vera.Layer0_Map_VShift);
        Assert.AreEqual(3, emulator.Vera.Layer0_Tile_HShift);
        Assert.AreEqual(4, emulator.Vera.Layer0_Tile_VShift);
    }

    [TestMethod]
    public async Task Layer0_Config_YShift_W1_H1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.Layer0_MapWidth = 0x1;
                e.Vera.Layer0_TileHeight = 0x1;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(6, emulator.Vera.Layer0_Map_HShift);
        Assert.AreEqual(5, emulator.Vera.Layer0_Map_VShift);
        Assert.AreEqual(3, emulator.Vera.Layer0_Tile_HShift);
        Assert.AreEqual(4, emulator.Vera.Layer0_Tile_VShift);
    }

    [TestMethod]
    public async Task Layer0_Config_YShift_W2_H1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.Layer0_MapWidth = 0x2;
                e.Vera.Layer0_TileHeight = 0x1;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(7, emulator.Vera.Layer0_Map_HShift);
        Assert.AreEqual(5, emulator.Vera.Layer0_Map_VShift);
        Assert.AreEqual(3, emulator.Vera.Layer0_Tile_HShift);
        Assert.AreEqual(4, emulator.Vera.Layer0_Tile_VShift);
    }

    [TestMethod]
    public async Task Layer0_Config_YShift_W3_H1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.Layer0_MapWidth = 0x3;
                e.Vera.Layer0_TileHeight = 0x1;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(8, emulator.Vera.Layer0_Map_HShift);
        Assert.AreEqual(5, emulator.Vera.Layer0_Map_VShift);
        Assert.AreEqual(3, emulator.Vera.Layer0_Tile_HShift);
        Assert.AreEqual(4, emulator.Vera.Layer0_Tile_VShift);
    }

    [TestMethod]
    public async Task Layer0_Config_Bitmap()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Vera.Layer0_BitMapMode = true)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0b00000100, emulator.Memory[0x9f2d]);
    }

    [TestMethod]
    public async Task Layer0_Config_ColourDepth()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Vera.Layer0_ColourDepth = 0x3)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0b00000011, emulator.Memory[0x9f2d]);
    }

    [TestMethod]
    public async Task Layer0_Config_All()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.Layer0_ColourDepth = 0x3;
                e.Vera.Layer0_BitMapMode = true;
                e.Vera.Layer0_MapWidth = 0x3;
                e.Vera.Layer0_MapHeight = 0x3;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0b11110111, emulator.Memory[0x9f2d]);
    }

    [TestMethod]
    public async Task Layer0_MapAddress()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Vera.Layer0_MapAddress = 0x10000)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x80, emulator.Memory[0x9f2e]);
    }

    [TestMethod]
    public async Task Layer0_TileAddress()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Vera.Layer0_TileAddress = 0x10000)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x80, emulator.Memory[0x9f2f]);
    }

    [TestMethod]
    public async Task Layer0_TileAddress_Full()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Vera.Layer0_TileAddress = 0x1ffff)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0xfc, emulator.Memory[0x9f2f]);
    }

    [TestMethod]
    public async Task Layer0_TileAddress_TileHeight()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Vera.Layer0_TileHeight = 1)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x02, emulator.Memory[0x9f2f]);
    }

    [TestMethod]
    public async Task Layer0_TileAddress_TileWidth()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Vera.Layer0_TileWidth = 1)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x01, emulator.Memory[0x9f2f]);
    }

    [TestMethod]
    public async Task Layer0_TileAddress_All()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.Layer0_TileWidth = 1;
                e.Vera.Layer0_TileHeight = 1;
                e.Vera.Layer0_TileAddress = 0x1ffff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0xff, emulator.Memory[0x9f2f]);
    }

    [TestMethod]
    public async Task Layer0_HScroll()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Vera.Layer0_HScroll = 0xffed)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0xed, emulator.Memory[0x9f30]);
        Assert.AreEqual(0x0f, emulator.Memory[0x9f31]);
    }

    [TestMethod]
    public async Task Layer0_VScroll()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Vera.Layer0_VScroll = 0xffed)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0xed, emulator.Memory[0x9f32]);
        Assert.AreEqual(0x0f, emulator.Memory[0x9f33]);
    }

    [TestMethod]
    public async Task Layer1_Config_Height()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Vera.Layer1_MapHeight = 0x3)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0b11000000, emulator.Memory[0x9f34]);
    }

    [TestMethod]
    public async Task Layer1_Config_Width()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Vera.Layer1_MapWidth = 0x3)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0b00110000, emulator.Memory[0x9f34]);
    }

    [TestMethod]
    public async Task Layer1_Config_YShift_W0_H0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.Layer1_MapWidth = 0x0;
                e.Vera.Layer1_TileHeight = 0x0;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(5, emulator.Vera.Layer1_Map_HShift);
        Assert.AreEqual(5, emulator.Vera.Layer1_Map_VShift);
        Assert.AreEqual(3, emulator.Vera.Layer1_Tile_HShift);
        Assert.AreEqual(3, emulator.Vera.Layer1_Tile_VShift);
    }

    [TestMethod]
    public async Task Layer1_Config_YShift_W1_H0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.Layer1_MapWidth = 0x1;
                e.Vera.Layer1_TileHeight = 0x0;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(6, emulator.Vera.Layer1_Map_HShift);
        Assert.AreEqual(5, emulator.Vera.Layer1_Map_VShift);
        Assert.AreEqual(3, emulator.Vera.Layer1_Tile_HShift);
        Assert.AreEqual(3, emulator.Vera.Layer1_Tile_VShift);
    }

    [TestMethod]
    public async Task Layer1_Config_YShift_W2_H0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.Layer1_MapWidth = 0x2;
                e.Vera.Layer1_TileHeight = 0x0;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(7, emulator.Vera.Layer1_Map_HShift);
        Assert.AreEqual(5, emulator.Vera.Layer1_Map_VShift);
        Assert.AreEqual(3, emulator.Vera.Layer1_Tile_HShift);
        Assert.AreEqual(3, emulator.Vera.Layer1_Tile_VShift);
    }

    [TestMethod]
    public async Task Layer1_Config_YShift_W3_H0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.Layer1_MapWidth = 0x3;
                e.Vera.Layer1_TileHeight = 0x0;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(8, emulator.Vera.Layer1_Map_HShift);
        Assert.AreEqual(5, emulator.Vera.Layer1_Map_VShift);
        Assert.AreEqual(3, emulator.Vera.Layer1_Tile_HShift);
        Assert.AreEqual(3, emulator.Vera.Layer1_Tile_VShift);
    }

    [TestMethod]
    public async Task Layer1_Config_YShift_W0_H1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.Layer1_MapWidth = 0x0;
                e.Vera.Layer1_TileHeight = 0x1;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(5, emulator.Vera.Layer1_Map_HShift);
        Assert.AreEqual(5, emulator.Vera.Layer1_Map_VShift);
        Assert.AreEqual(3, emulator.Vera.Layer1_Tile_HShift);
        Assert.AreEqual(4, emulator.Vera.Layer1_Tile_VShift);
    }

    [TestMethod]
    public async Task Layer1_Config_YShift_W1_H1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.Layer1_MapWidth = 0x1;
                e.Vera.Layer1_TileHeight = 0x1;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(6, emulator.Vera.Layer1_Map_HShift);
        Assert.AreEqual(5, emulator.Vera.Layer1_Map_VShift);
        Assert.AreEqual(3, emulator.Vera.Layer1_Tile_HShift);
        Assert.AreEqual(4, emulator.Vera.Layer1_Tile_VShift);
    }

    [TestMethod]
    public async Task Layer1_Config_YShift_W2_H1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.Layer1_MapWidth = 0x2;
                e.Vera.Layer1_TileHeight = 0x1;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(7, emulator.Vera.Layer1_Map_HShift);
        Assert.AreEqual(5, emulator.Vera.Layer1_Map_VShift);
        Assert.AreEqual(3, emulator.Vera.Layer1_Tile_HShift);
        Assert.AreEqual(4, emulator.Vera.Layer1_Tile_VShift);
    }

    [TestMethod]
    public async Task Layer1_Config_YShift_W3_H1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.Layer1_MapWidth = 0x3;
                e.Vera.Layer1_TileHeight = 0x1;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(8, emulator.Vera.Layer1_Map_HShift);
        Assert.AreEqual(5, emulator.Vera.Layer1_Map_VShift);
        Assert.AreEqual(3, emulator.Vera.Layer1_Tile_HShift);
        Assert.AreEqual(4, emulator.Vera.Layer1_Tile_VShift);
    }

    [TestMethod]
    public async Task Layer1_Config_Bitmap()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Vera.Layer1_BitMapMode = true)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0b00000100, emulator.Memory[0x9f34]);
    }

    [TestMethod]
    public async Task Layer1_Config_ColourDepth()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Vera.Layer1_ColourDepth = 0x3)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0b00000011, emulator.Memory[0x9f34]);
    }

    [TestMethod]
    public async Task Layer1_Config_All()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.Layer1_ColourDepth = 0x3;
                e.Vera.Layer1_BitMapMode = true;
                e.Vera.Layer1_MapWidth = 0x3;
                e.Vera.Layer1_MapHeight = 0x3;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0b11110111, emulator.Memory[0x9f34]);
    }

    [TestMethod]
    public async Task Layer1_MapAddress()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Vera.Layer1_MapAddress = 0x10000)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x80, emulator.Memory[0x9f35]);
    }

    [TestMethod]
    public async Task Layer1_TileAddress()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Vera.Layer1_TileAddress = 0x10000)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x80, emulator.Memory[0x9f36]);
    }

    [TestMethod]
    public async Task Layer1_TileAddress_Full()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Vera.Layer1_TileAddress = 0x1ffff)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0xfc, emulator.Memory[0x9f36]);
    }

    [TestMethod]
    public async Task Layer1_TileAddress_TileHeight()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Vera.Layer1_TileHeight = 1)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x02, emulator.Memory[0x9f36]);
    }

    [TestMethod]
    public async Task Layer1_TileAddress_TileWidth()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Vera.Layer1_TileWidth = 1)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x01, emulator.Memory[0x9f36]);
    }

    [TestMethod]
    public async Task Layer1_TileAddress_All()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.Layer1_TileWidth = 1;
                e.Vera.Layer1_TileHeight = 1;
                e.Vera.Layer1_TileAddress = 0x1ffff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0xff, emulator.Memory[0x9f36]);
    }

    [TestMethod]
    public async Task Layer1_HScroll()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Vera.Layer1_HScroll = 0xffed)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0xed, emulator.Memory[0x9f37]);
        Assert.AreEqual(0x0f, emulator.Memory[0x9f38]);
    }

    [TestMethod]
    public async Task Layer1_VScroll()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Vera.Layer1_VScroll = 0xffed)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0xed, emulator.Memory[0x9f39]);
        Assert.AreEqual(0x0f, emulator.Memory[0x9f3a]);
    }

    [TestMethod]
    public async Task Interrupt_Vsync()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.Interrupt_VSync = true;
                e.InterruptDisable = true; // prevent actual interrupt handling
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x01, emulator.Memory[0x9f26]);
        Assert.AreEqual(0x00, emulator.Memory[0x9f28]);
    }

    [TestMethod]
    public async Task Interrupt_Line()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.Interrupt_Line = true;
                e.InterruptDisable = true; // prevent actual interrupt handling
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x02, emulator.Memory[0x9f26]);
        Assert.AreEqual(0x00, emulator.Memory[0x9f28]);
    }

    [TestMethod]
    public async Task Interrupt_SpCol()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.Interrupt_SpCol = true;
                e.InterruptDisable = true; // prevent actual interrupt handling
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x04, emulator.Memory[0x9f26]);
        Assert.AreEqual(0x00, emulator.Memory[0x9f28]);
    }

    [TestMethod]
    public async Task Interrupt_Aflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.Interrupt_AFlow = true;
                e.InterruptDisable = true; // prevent actual interrupt handling
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x08, emulator.Memory[0x9f26]);
        Assert.AreEqual(0x00, emulator.Memory[0x9f28]);
    }

    [TestMethod]
    public async Task Interrupt_LineNum()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Vera.Interrupt_LineNum = 0x1ff;
                e.InterruptDisable = true; // prevent actual interrupt handling
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x80, emulator.Memory[0x9f26]);
        Assert.AreEqual(0xff, emulator.Memory[0x9f28]);
    }

    [TestMethod]
    public async Task Palette_1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp").Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Common.PixelRgba(0xff, 0xff, 0xff), emulator.Palette[1]);
    }


    [TestMethod]
    public async Task Palette_2()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp").Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Common.PixelRgba(0x88, 0x00, 0x00), emulator.Palette[2]);
    }


    [TestMethod]
    public async Task Palette_3()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp").Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Common.PixelRgba(0xaa, 0xff, 0xee), emulator.Palette[3]);
    }

    [TestMethod]
    public async Task Palette_255()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp").Run();
        var emulator = run.Emulator;

        Assert.AreEqual(new Common.PixelRgba(0xff, 0x00, 0xbb), emulator.Palette[255]);
    }
}