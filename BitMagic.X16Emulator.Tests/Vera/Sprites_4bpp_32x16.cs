using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Vera.Display;

[TestClass]
public class Sprites_4bpp_32x16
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
                e.Sprites[0].Mode = 0b0011000; // 4bpp 32 x 16
                e.Sprites[0].Width = 32;
                e.Sprites[0].Height = 16;
                e.Sprites[0].X = 10;
                e.Sprites[0].Y = 10;

                e.Sprites[1].Depth = 1;
                e.Sprites[1].Mode = 0b0011000; // 4bpp 32 x 16
                e.Sprites[1].Width = 32;
                e.Sprites[1].Height = 16;
                e.Sprites[1].X = 20;
                e.Sprites[1].Y = 20;
                e.Sprites[1].PaletteOffset = 1;


                var index = 0;
                for (var y = 0; y < 32; y++) // 4bpp so halve
                {
                    for (var x = 0; x < 16; x++)
                    {
                        e.Vera.Vram[index++] = (byte)(x == 15 ? 0x44 : 0x22);
                    }
                }
            })
            .Run();
        var emulator = run.Emulator;

        //emulator.SaveDisplay(@"C:\Documents\Source\BitMagic\BitMagic.X16Emulator\BitMagic.X16Emulator.Tests\Vera\Images\sprites_4bpp_32x16_depth1.png");

        emulator.CompareImage(@"Vera\Images\sprites_4bpp_32x16_depth1.png");
    }
}