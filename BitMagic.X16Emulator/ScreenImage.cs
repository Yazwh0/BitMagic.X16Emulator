using BitMagic.Common;

namespace BitMagic.X16Emulator;

/// <summary>
/// The visible 640x480 display as an image: VERA's six layers blended in compositing order, the way X16E's window
/// shows them (the debug layer is left out, so it's what the hardware would show).
/// </summary>
public static class ScreenImage
{
    public const int Width = 640;
    public const int Height = 480;

    /// <summary>
    /// The display as it's been drawn so far, which is torn if the emulator stopped mid-frame.
    /// </summary>
    public static unsafe RgbaImage Render(Emulator emulator)
    {
        const int layerSize = 800 * 525;
        var display = (PixelRgba*)emulator.DisplayPtr;
        var image = new RgbaImage(Width, Height);

        for (var y = 0; y < Height; y++)
        {
            var row = image.GetRow(y);

            for (var x = 0; x < Width; x++)
            {
                var pixelIdx = y * 800 + x;
                int r = 0, g = 0, b = 0;

                for (var layer = 0; layer < 6; layer++)
                {
                    var src = display[layer * layerSize + pixelIdx];
                    var a = src.A;

                    if (a == 0)
                        continue;

                    if (a == 0xff)
                    {
                        r = src.R; g = src.G; b = src.B;
                        continue;
                    }

                    r = (src.R * a + r * (255 - a) + 127) / 255;
                    g = (src.G * a + g * (255 - a) + 127) / 255;
                    b = (src.B * a + b * (255 - a) + 127) / 255;
                }

                row[x] = new PixelRgba((byte)r, (byte)g, (byte)b);
            }
        }

        return image;
    }

    /// <summary>
    /// A whole frame drawn from VERA as it is now, without running the CPU. Only call while the emulator isn't running.
    /// </summary>
    public static RgbaImage RenderFromState(Emulator emulator)
    {
        RgbaImage? image = null;
        emulator.RenderAhead(emulator.RenderAheadCycles(Emulator.DisplayRenderMode.FromState), () => image = Render(emulator));
        return image!;
    }
}
