using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Vera.Display;

[TestClass]
public class Sprites_Depth
{
    [TestMethod]
    public async Task Render_Depth1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sei

                lda #01
                sta ISR             ; clear VSYNC first: VERA sets it every frame, whatever IEN says
                sta IEN
                wai
                sta ISR     ; clear interrupt and wait for second frame
                wai

                stp")
            .Setup(e =>
            {
                e.Vera.SpriteEnable = true;
                e.Sprites[0].Depth = 1;
                e.Sprites[0].Mode = 0b1000000; // 8bpp
                e.Sprites[0].X = 10;
                e.Sprites[0].Y = 10;

                e.Sprites[1].Depth = 1;
                e.Sprites[1].Mode = 0b1000000; // 8bpp
                e.Sprites[1].X = 14;
                e.Sprites[1].Y = 14;

                var index = 0;
                for (var y = 0; y < 8; y++)
                {
                    for (var x = 0; x < 8; x++)
                    {
                        e.Vera.Vram[index++] = (byte)(x + (y * 8) + 1);
                    }
                }
            })
            .Run();
        var emulator = run.Emulator;

        //emulator.SaveDisplay(@"C:\Documents\Source\BitMagic\BitMagic.X16Emulator\BitMagic.X16Emulator.Tests\Vera\Images\sprites_8bpp_8x8_depth1.png");

        emulator.CompareImage(@"Vera\Images\sprites_8bpp_8x8_depth1.png");
    }

    [TestMethod]
    public async Task Render_Depth2()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sei

                lda #01
                sta ISR             ; clear VSYNC first: VERA sets it every frame, whatever IEN says
                sta IEN
                wai
                sta ISR     ; clear interrupt and wait for second frame
                wai

                stp")
            .Setup(e =>
            {
                e.Vera.SpriteEnable = true;
                e.Sprites[0].Depth = 2;
                e.Sprites[0].Mode = 0b1000000; // 8bpp
                e.Sprites[0].X = 10;
                e.Sprites[0].Y = 10;

                e.Sprites[1].Depth = 2;
                e.Sprites[1].Mode = 0b1000000; // 8bpp
                e.Sprites[1].X = 14;
                e.Sprites[1].Y = 14;

                var index = 0;
                for (var y = 0; y < 8; y++)
                {
                    for (var x = 0; x < 8; x++)
                    {
                        e.Vera.Vram[index++] = (byte)(x + (y * 8) + 1);
                    }
                }
            })
            .Run();
        var emulator = run.Emulator;

        //emulator.SaveDisplay(@"C:\Documents\Source\BitMagic\BitMagic.X16Emulator\BitMagic.X16Emulator.Tests\Vera\Images\sprites_8bpp_8x8_depth2.png");

        emulator.CompareImage(@"Vera\Images\sprites_8bpp_8x8_depth2.png");
    }

    [TestMethod]
    public async Task Render_Depth3()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sei

                lda #01
                sta ISR             ; clear VSYNC first: VERA sets it every frame, whatever IEN says
                sta IEN
                wai
                sta ISR     ; clear interrupt and wait for second frame
                wai

                stp")
            .Setup(e =>
            {
                e.Vera.SpriteEnable = true;
                e.Sprites[0].Depth = 3;
                e.Sprites[0].Mode = 0b1000000; // 8bpp
                e.Sprites[0].X = 10;
                e.Sprites[0].Y = 10;

                e.Sprites[1].Depth = 3;
                e.Sprites[1].Mode = 0b1000000; // 8bpp
                e.Sprites[1].X = 14;
                e.Sprites[1].Y = 14;

                var index = 0;
                for (var y = 0; y < 8; y++)
                {
                    for (var x = 0; x < 8; x++)
                    {
                        e.Vera.Vram[index++] = (byte)(x + (y * 8) + 1);
                    }
                }
            })
            .Run();
        var emulator = run.Emulator;

        //emulator.SaveDisplay(@"C:\Documents\Source\BitMagic\BitMagic.X16Emulator\BitMagic.X16Emulator.Tests\Vera\Images\sprites_8bpp_8x8_depth3.png");

        emulator.CompareImage(@"Vera\Images\sprites_8bpp_8x8_depth3.png");
    }

    [TestMethod]
    public async Task Render_MultiDepth()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sei

                lda #01
                sta ISR             ; clear VSYNC first: VERA sets it every frame, whatever IEN says
                sta IEN
                wai
                sta ISR     ; clear interrupt and wait for second frame
                wai

                stp")
            .Setup(e =>
            {
                e.Vera.SpriteEnable = true;
                e.Sprites[0].Depth = 3;
                e.Sprites[0].Mode = 0b1000000; // 8bpp
                e.Sprites[0].X = 10;
                e.Sprites[0].Y = 10;

                e.Sprites[1].Depth = 2;
                e.Sprites[1].Mode = 0b1000000; // 8bpp
                e.Sprites[1].X = 14;
                e.Sprites[1].Y = 14;

                e.Sprites[2].Depth = 1;
                e.Sprites[2].Mode = 0b1000000; // 8bpp
                e.Sprites[2].X = 18;
                e.Sprites[2].Y = 18;

                var index = 0;
                for (var y = 0; y < 8; y++)
                {
                    for (var x = 0; x < 8; x++)
                    {
                        e.Vera.Vram[index++] = (byte)(x + (y * 8) + 1);
                    }
                }
            })
            .Run();
        var emulator = run.Emulator;

        //emulator.SaveDisplay(@"C:\Documents\Source\BitMagic\BitMagic.X16Emulator\BitMagic.X16Emulator.Tests\Vera\Images\sprites_8bpp_8x8_multidepth.png");

        emulator.CompareImage(@"Vera\Images\sprites_8bpp_8x8_multidepth.png");
    }
}