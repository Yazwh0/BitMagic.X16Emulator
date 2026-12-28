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

        var templateResult = await X16TestTemplate.Build(project.Code, "unittest.bmasm", new TemplateOptions(), new NullLogger());

        //templateResult.Parent = project.Code;
        project.Code = templateResult;

        return await Emulate(project, emulator, dontChangeEmulatorOptions, expectedResult);
    }

    /// <summary>
    /// See <see cref="X16TestTemplate.Build(IReadOnlyDictionary{string, string}, string, IEmulatorLogger?)"/>.
    /// </summary>
    public static Task<MacroAssembler.ProcessResult> BuildTemplateFiles(IReadOnlyDictionary<string, string> files, string main = "main.bmasm", IEmulatorLogger? logger = null) =>
        X16TestTemplate.Build(files, main, logger);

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
    /// See <see cref="EmulatorExtensions.EmulateTimeout"/>.
    /// </summary>
    public static TimeSpan EmulateTimeout
    {
        get => EmulatorExtensions.EmulateTimeout;
        set => EmulatorExtensions.EmulateTimeout = value;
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