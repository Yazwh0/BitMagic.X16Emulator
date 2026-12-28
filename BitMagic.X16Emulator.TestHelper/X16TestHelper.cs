using System.Diagnostics;
using BitMagic.Common;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using BitMagic.TemplateEngine.Compiler;
using BitMagic.TemplateEngine.X16;
using BitMagic.Compiler;
using BitMagic.Compiler.Files;
using BitMagic.X16Emulator.Snapshot;

namespace BitMagic.X16Emulator.TestHelper;

public static class X16TestHelper
{
    /// <summary>
    /// The standard test Emulator. Always backed by MockZiModemHost, never the real
    /// zimodem_host.dll -- no background thread, no network/port activity. Tests that
    /// specifically need to exercise real ZiModem/firmware behaviour are out of scope for
    /// this helper and should construct their own Emulator directly. The mock is kept
    /// alive for exactly as long as the Emulator is, via ZiModemHostFunctions.KeepAlive.
    ///
    /// EnableWifi defaults to off (Emulator.EnableWifi), so the UART/wifi card registers
    /// are absent unless explicitly enabled; set here (before the first Emulate() call,
    /// as required) so the Uart/* tests keep exercising the card without every test
    /// having to opt in individually.
    /// </summary>
    public static Emulator NewEmulator()
        => NewEmulator(new MockZiModemHost().Exports);

    /// <summary>
    /// Same as <see cref="NewEmulator()"/> (including EnableWifi), but for tests that need
    /// their own inspectable MockZiModemHost instance (e.g. to assert on SentBytes or feed
    /// inbound bytes) rather than the throwaway one NewEmulator() builds internally.
    /// </summary>
    public static Emulator NewEmulator(ZiModemHostFunctions ziModemHostOverride)
    {
        var emulator = new Emulator(new EmulatorOptions { ZiModemHostOverride = ziModemHostOverride });
        emulator.EnableWifi = true;
        return emulator;
    }

    public static async Task<Emulator> EmulateTemplate(string code, Emulator? emulator = null, bool dontChangeEmulatorOptions = false, Emulator.EmulatorResult expectedResult = Emulator.EmulatorResult.DebugOpCode)
        => (await EmulateTemplateChanges(code, emulator, dontChangeEmulatorOptions, expectedResult)).Emulator;

    public static async Task<Emulator> Emulate(string code, Emulator? emulator = null, bool dontChangeEmulatorOptions = false, Emulator.EmulatorResult expectedResult = Emulator.EmulatorResult.DebugOpCode)
        => (await EmulateChanges(code, emulator, dontChangeEmulatorOptions, expectedResult, false)).Emulator;

    public static async Task<(Emulator Emulator, Snapshot.Snapshot Snapshot)> EmulateTemplateChanges(string code, Emulator? emulator = null, bool dontChangeEmulatorOptions = false, Emulator.EmulatorResult expectedResult = Emulator.EmulatorResult.DebugOpCode)
    {
        var project = new Project();

        project.Code = new StaticTextFile(code, Path.Combine(Directory.GetCurrentDirectory(), "unittest.bmasm"));

        var templateResult = await BuildTemplate(project.Code, "unittest.bmasm", new TemplateOptions(), new NullLogger());

        //templateResult.Parent = project.Code;
        project.Code = templateResult;

        return await Emulate(project, emulator, dontChangeEmulatorOptions, expectedResult);
    }

    private static readonly SemaphoreSlim _templateLock = new(1, 1);

    /// <summary>
    /// Runs the template engine, one at a time: it can't build two at once, as they share the bin folder and the names of
    /// the libraries it loads, and a new MSTest project runs its tests in parallel.
    /// </summary>
    internal static async Task<MacroAssembler.ProcessResult> BuildTemplate(SourceFileBase source, string filename, TemplateOptions options, IEmulatorLogger logger)
    {
        await _templateLock.WaitAsync();
        try
        {
            return await CsasmEngine.CreateEngine().ProcessFile(source, filename, options, logger);
        }
        finally
        {
            _templateLock.Release();
        }
    }

    /// <summary>
    /// Writes the files to a new folder and runs the template engine on the main one, so it
    /// can import the others.
    /// </summary>
    public static async Task<MacroAssembler.ProcessResult> BuildTemplateFiles(IReadOnlyDictionary<string, string> files, string main = "main.bmasm", IEmulatorLogger? logger = null)
    {
        var folder = Path.Combine(Path.GetTempPath(), "BitMagic.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);

        foreach (var (name, content) in files)
        {
            var path = Path.Combine(folder, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!); // names can include a folder
            File.WriteAllText(path, content);
        }

        var source = new BitMagicProjectFile(Path.Combine(folder, main));
        await source.Load();

        var options = new TemplateOptions { BinFolder = Path.Combine(folder, "bin"), Rebuild = true };

        return await BuildTemplate(source, source.Path, options, logger ?? new NullLogger());
    }

    /// <summary>
    /// <see cref="BuildTemplateFiles"/>, then assembles and runs the result from $810.
    /// </summary>
    public static async Task<(Emulator Emulator, Snapshot.Snapshot Snapshot, MacroAssembler.ProcessResult Template)> EmulateTemplateFiles(IReadOnlyDictionary<string, string> files, string main = "main.bmasm", Emulator? emulator = null)
    {
        var template = await BuildTemplateFiles(files, main);
        var project = new Project { Code = template };

        var (resultEmulator, snapshot) = await Emulate(project, emulator);

        return (resultEmulator, snapshot, template);
    }

    public static Task<(Emulator Emulator, Snapshot.Snapshot Snapshot)> EmulateChanges(string code, Emulator? emulator = null, bool dontChangeEmulatorOptions = false, Emulator.EmulatorResult expectedResult = Emulator.EmulatorResult.DebugOpCode, bool displayOutput = true)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new Exception("No code to compile");

        var project = new Project();

        project.Code = new StaticTextFile(code, "unittest.bmasm");

        //var engine = CsasmEngine.CreateEngine();

        //var templateResult = await engine.ProcessFile(project.Code, "unittest.bmasm", new TemplateOptions(), new NullLogger());

        //templateResult.Parent = project.Code;
        //project.Code = templateResult;

        return Emulate(project, emulator, dontChangeEmulatorOptions, expectedResult, displayOutput);
    }

    private static async Task<(Emulator Emulator, Snapshot.Snapshot Snapshot)> Emulate(Project project, Emulator? emulator = null, bool dontChangeEmulatorOptions = false, Emulator.EmulatorResult expectedResult = Emulator.EmulatorResult.DebugOpCode, bool displayOutput = true)
    {
        var compiler = new Compiler.Compiler(project, new(), new NullLogger()); // code, new NullLogger());

        emulator ??= new Emulator();

        if (!dontChangeEmulatorOptions)
        {
            emulator.Brk_Causes_Stop = true;
        }

        var compileResult = await compiler.Compile();

        var prg = compileResult.Data["Main"].ToArray();

        int address = 0x801;
        for (var i = 2; i < prg.Length; i++) // 2 byte header
            emulator.Memory[address++] = prg[i];

        emulator.Pc = 0x810;

        var snapshot = emulator.Snapshot();

        var stopWatch = new Stopwatch();

        stopWatch.Start();

        var emulateResult = emulator.EmulateWithTimeout();

        stopWatch.Stop();

        var ts = stopWatch.Elapsed;

        if (displayOutput)
        {
            emulator.DisplayState(ts);
        }

        if (emulateResult != expectedResult)
            Assert.Fail($"Emulate Result is not from a {expectedResult}. Actual: {emulateResult}");

        return (emulator, snapshot);
    }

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

public class NullLogger : IEmulatorLogger
{
    public void Log(string message)
    {
    }

    public void LogError(string message)
    {
    }

    public void LogError(string message, ISourceFile source, int lineNumber)
    {
    }

    public void LogLine(string message)
    {
    }
}

public static class SpanExtensions
{
    public static Span<byte> Set(this Span<byte> span, IEnumerable<byte> toSet, int index = 0)
    {
        foreach (var i in toSet)
        {
            span[index++] = i;
        }

        return span;
    }
}