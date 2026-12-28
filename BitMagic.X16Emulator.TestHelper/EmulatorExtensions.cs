using BitMagic.Common;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.TestHelper;

/// <summary>
/// Running and checking an <see cref="Emulator"/> in a test: its registers and flags, and what's on the display.
/// </summary>
public static class EmulatorExtensions
{
    /// <summary>
    /// How long one Emulate() call can run in a test before it is stopped.
    /// </summary>
    public static TimeSpan EmulateTimeout { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Emulate(), but stops the emulator and fails the test if it runs past the timeout. The MSTest timeout can't
    /// stop the native loop, it just abandons the thread, which then carries on running alongside the other tests.
    /// </summary>
    public static Emulator.EmulatorResult EmulateWithTimeout(this Emulator emulator, TimeSpan? timeout = null)
    {
        timeout ??= EmulateTimeout;

        using var cancellation = new CancellationTokenSource(timeout.Value);

        Emulator.EmulatorResult result;
        using (cancellation.Token.Register(() => emulator.Control = Control.Stop)) // dispose waits for the callback
            result = emulator.Emulate();

        if (cancellation.IsCancellationRequested)
            Assert.Fail($"Emulation didn't finish within {timeout.Value.TotalSeconds}s. Stopped at PC ${emulator.Pc:X4}.");

        return result;
    }

    public static void DisplayState(this Emulator emulator, TimeSpan? ts = null)
    {
        if (ts != null)
            Console.WriteLine($"Time:\t{ts.Value.Hours:00}:{ts.Value.Minutes:00}:{ts.Value.Seconds:00}.{(ts.Value.Milliseconds / 10):00}");
        Console.WriteLine($"A:   \t${emulator.A:X2}");
        Console.WriteLine($"X:   \t${emulator.X:X2}");
        Console.WriteLine($"Y:   \t${emulator.Y:X2}");
        Console.WriteLine($"PC:  \t${emulator.Pc:X4}");
        Console.WriteLine($"SP:  \t${emulator.StackPointer:X4}");

        Console.WriteLine($"Ticks:\t${emulator.Clock:X4}");

        Console.Write("Flags:\t[");
        Console.Write(emulator.Negative ? "N" : " ");
        Console.Write(emulator.Overflow ? "V" : " ");
        Console.Write(" ");
        Console.Write(emulator.BreakFlag ? "B" : " ");
        Console.Write(emulator.Decimal ? "D" : " ");
        Console.Write(emulator.InterruptDisable ? "I" : " ");
        Console.Write(emulator.Zero ? "Z" : " ");
        Console.Write(emulator.Carry ? "C]" : " ]");
        Console.WriteLine();
        if (ts != null)
            Console.WriteLine($"Speed:\t{emulator.Clock / ts.Value.TotalSeconds / 1000000.0:0.00}Mhz");
        Console.WriteLine();
        Console.WriteLine($"D0 Adr:\t${emulator.Vera.Data0_Address:X5} (step ${emulator.Vera.Data0_Step:X2})");
        Console.WriteLine($"D1 Adr:\t${emulator.Vera.Data1_Address:X5} (step ${emulator.Vera.Data1_Step:X2})");
        Console.WriteLine();
        Console.WriteLine($"Beam:\t{emulator.Vera.Beam_X}, {emulator.Vera.Beam_Y} ({emulator.Vera.Beam_Position})");
        Console.WriteLine();
    }

    public static void AssertState(this Emulator emulator, byte? A = null, byte? X = null, byte? Y = null, ushort? Pc = null, ulong? Clock = null, uint? stackPointer = null)
    {
        if (A != null)
            Assert.AreEqual(A, emulator.A, $"A doesn't match: ${emulator.A:X2}");

        if (X != null)
            Assert.AreEqual(X, emulator.X, $"X doesn't match: ${emulator.X:X2}");

        if (Y != null)
            Assert.AreEqual(Y, emulator.Y, $"Y doesn't match: ${emulator.Y:X2}");

        if (Pc != null)
            Assert.AreEqual(Pc, emulator.Pc, $"PC doesn't match: ${emulator.Pc:X4}");

        if (Clock != null)
            Assert.AreEqual(Clock, emulator.Clock - 3, $"Clock doesn't match: ${emulator.Clock - 3:X4}"); // add on stp clock cycles

        if (stackPointer != null)
            Assert.AreEqual(stackPointer, emulator.StackPointer, $"SP doesn't match: ${emulator.StackPointer:X4}");
    }

    public static void AssertFlags(this Emulator emulator, bool Zero = false, bool Negative = false, bool Overflow = false, bool Carry = false, bool InterruptDisable = false, bool Decimal = false, bool Interrupt = false, bool Nmi = false)
    {
        Assert.AreEqual(Zero, emulator.Zero, "Zero flag doesn't match");
        Assert.AreEqual(Negative, emulator.Negative, "Negative flag doesn't match");
        Assert.AreEqual(Overflow, emulator.Overflow, "Overflow flag doesn't match");
        Assert.AreEqual(Carry, emulator.Carry, "Carry flag doesn't match");
        Assert.AreEqual(InterruptDisable, emulator.InterruptDisable, "Interrupt Disable flag doesn't match");
        Assert.AreEqual(Decimal, emulator.Decimal, "Decimal flag doesn't match");
        Assert.AreEqual(Interrupt, emulator.Interrupt, "Interrupt doesn't match");
        Assert.AreEqual(Nmi, emulator.Nmi, "Nmi doesn't match");
    }

    public static void SaveDisplay(this Emulator emulator, string filename)
    {
        var image = new RgbaImage(800, 640 * 6);

        // display is 6 layers of 800x525, stacked one after another
        emulator.Display[..(800 * 525 * 6)].CopyTo(image.Pixels);

        using var fs = new FileStream(filename, FileMode.Create);
        ImageFile.SavePng(image, fs);
    }

    public static void CompareImage(this Emulator emulator, string filename)
    {
        var image = ImageFile.Load(filename);

        var pixels = emulator.Display;

        for (var l = 0; l < 6; l++)
        {
            for (var y = 0; y < 525; y++)
            {
                var actual = pixels.Slice((l * 525 + y) * 800, 800);
                var expected = image.GetRow(l * 525 + y)[..800];

                var x = expected.CommonPrefixLength(actual);
                if (x == 800)
                    continue;

                SaveDisplay(emulator, filename + ".actual.png"); // to compare by eye
                Assert.AreEqual(expected[x], actual[x], $"At {x},{y} on display layer {l}.");
            }
        }
    }
}
