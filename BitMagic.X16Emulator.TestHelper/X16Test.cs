using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using BitMagic.Common;
using BitMagic.Compiler;
using BitMagic.Compiler.Files;
using BitMagic.Cpu;
using BitMagic.Machines;
using BitMagic.TemplateEngine.Compiler;
using BitMagic.TemplateEngine.X16;
using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TestAssert = Microsoft.VisualStudio.TestTools.UnitTesting.Assert;

namespace BitMagic.X16Emulator.TestHelper;

/// <summary>
/// Sets up and runs a test: what the machine starts as (blank, a state saved by an earlier run, or a .x16snap file),
/// the code to run in it, then <see cref="Run"/> to the first stp. The result keeps the build's names, so a test can
/// check memory by name rather than by address.
/// <code>
/// var setup = await X16Test.Code(setupCode).Run();     // to the first stp
/// var initialised = setup.SaveState();                  // keep the machine, and its names, there
///
/// var test = await X16Test.From(initialised).Run();    // carry on from the stp, to the next
/// test.Compare().Is("counter", 1).IgnoreVera().IgnoreVia().AssertNoOtherChanges();
/// </code>
/// </summary>
public sealed class X16Test
{
    private string? _code;
    private bool _template;
    private IReadOnlyDictionary<string, string>? _templateFiles;
    private string _templateMain = "";
    private X16TestState? _state;
    private string? _snapshotFile;
    private string? _romFile;
    private string? _cpu;
    private bool _boot;
    private string? _bootCode;
    private bool _bootTemplate;
    private bool _wifi;
    private MockZiModemHost? _modem;
    private readonly List<Action<Emulator>> _setup = new();
    private readonly List<(MemoryAreas Area, int Address, byte[] Data)> _loads = new();
    private readonly List<(string Path, byte[] Data)> _sdCardFiles = new();
    private Emulator.EmulatorResult _expected = Emulator.EmulatorResult.DebugOpCode;

    private X16Test() { }

    /// <summary>
    /// Runs this code, assembled as it is: put at $0801, run from $0810.
    /// </summary>
    public static X16Test Code(string code) => new X16Test().WithCode(code, false);

    /// <summary>
    /// Runs this code through the template engine first, so it can use C#, imports and libraries.
    /// </summary>
    public static X16Test Template(string code) => new X16Test().WithCode(code, true);

    /// <summary>
    /// Writes these files, by name, to a new folder and runs the template engine on the main one, so it can import the
    /// others. The template's result is the run's <see cref="X16TestRun.Template"/>.
    /// </summary>
    public static X16Test TemplateFiles(IReadOnlyDictionary<string, string> files, string main = "main.bmasm") =>
        new X16Test().WithTemplateFiles(files, main);

    /// <summary>
    /// Starts from a state saved by an earlier run. With no code, it carries on from where that run stopped.
    /// </summary>
    public static X16Test From(X16TestState state) => new X16Test().WithState(state);

    /// <summary>
    /// Starts from a .x16snap, eg one saved from the debugger. With no code, it carries on from where it was taken.
    /// </summary>
    public static X16Test FromSnapshot(string filename) => new X16Test().WithSnapshot(filename);

    /// <summary>
    /// Starts from the ROM booted, with the kernal and BASIC set up. See <see cref="Booted"/>.
    /// </summary>
    public static X16Test Boot(string? setupCode = null, bool template = false) => new X16Test().Booted(setupCode, template);

    /// <summary>
    /// Starts from the ROM booted, as a user's program starts: an AUTOBOOT.X16 loads and runs a program, and the
    /// machine is saved at its first stp. Without setupCode the program is just a SYS 2064 and a stp. With it, that
    /// code is the program, so it can set the machine up further, and a test with no code of its own carries on
    /// after its stp, with its names. Each boot is done once and kept, see <see cref="X16TestBoot"/>. The test is
    /// inconclusive if there's no ROM.
    /// </summary>
    public X16Test Booted(string? setupCode = null, bool template = false)
    {
        _boot = true;
        _bootCode = setupCode;
        _bootTemplate = template;
        _state = null;
        _snapshotFile = null;
        return this;
    }

    public X16Test WithCode(string code, bool template = false)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("No code to compile", nameof(code));

        _code = code;
        _template = template;
        _templateFiles = null;
        return this;
    }

    /// <summary>
    /// The code to run, as <see cref="TemplateFiles"/>.
    /// </summary>
    public X16Test WithTemplateFiles(IReadOnlyDictionary<string, string> files, string main = "main.bmasm")
    {
        if (!files.ContainsKey(main))
            throw new ArgumentException($"There's no {main} in the files", nameof(files));

        _templateFiles = files;
        _templateMain = main;
        _code = null;
        return this;
    }

    /// <summary>
    /// Changes the machine before the run, eg its registers, memory or breakpoints. Done after the state and any data
    /// are loaded, and before the code is, which then sets the PC. Can be used more than once, they're done in order.
    /// </summary>
    public X16Test Setup(Action<Emulator> setup)
    {
        _setup.Add(setup);
        return this;
    }

    /// <summary>
    /// Fits the WiFi card, at $9FE0. There's no real modem on it: give a <see cref="MockZiModemHost"/> to send bytes to
    /// the X16 and see what it sends back.
    /// </summary>
    public X16Test Wifi(MockZiModemHost? modem = null)
    {
        _wifi = true;
        _modem = modem;
        return this;
    }

    /// <summary>
    /// Starts from a state saved by an earlier run. Any code given is loaded into it and run from $0810.
    /// </summary>
    public X16Test WithState(X16TestState state)
    {
        _state = state;
        _snapshotFile = null;
        _boot = false;
        return this;
    }

    /// <summary>
    /// Starts from a .x16snap. Any code given is loaded into it and run from $0810.
    /// </summary>
    public X16Test WithSnapshot(string filename)
    {
        _snapshotFile = filename;
        _state = null;
        _boot = false;
        return this;
    }

    /// <summary>
    /// The ROM to load. Without one the ROM is empty, unless the test boots or its snapshot was taken with a ROM, when
    /// it's found as <see cref="X16TestBoot.FindRom"/> says.
    /// </summary>
    public X16Test WithRom(string filename)
    {
        _romFile = filename;
        return this;
    }

    /// <summary>
    /// The CPU to fit, by the names a project file's "cpu" has. Without this it's the one the code's .cpu says, or the
    /// state's. It's what the code is built for too, if that doesn't say.
    /// </summary>
    public X16Test WithCpu(string name)
    {
        _cpu = name;
        return this;
    }

    /// <summary>
    /// Puts these bytes in memory before the code. For banked RAM the address is the bank and the address in it, eg
    /// $01A000, and it carries on into the next bank. Loaded after the state, and before the code.
    /// </summary>
    public X16Test Load(byte[] data, MemoryAreas area, int address)
    {
        _loads.Add((area, address, data));
        return this;
    }

    /// <summary>
    /// Puts a file in memory before the code, as <see cref="Load(byte[], MemoryAreas, int)"/>.
    /// </summary>
    public X16Test Load(string filename, MemoryAreas area, int address) => Load(ReadFile(filename), area, address);

    /// <summary>
    /// Puts a PRG in memory at its load address, from its first two bytes.
    /// </summary>
    public X16Test LoadPrg(string filename)
    {
        var prg = ReadFile(filename);

        if (prg.Length < 2)
            TestAssert.Fail($"{filename} is too short to be a PRG.");

        return Load(prg[2..], MemoryAreas.Ram, prg[0] + (prg[1] << 8));
    }

    /// <summary>
    /// Puts a file on the SD card, for the program to open or LOAD through the kernal. sdCardPath can have folders,
    /// eg "DATA/LEVEL1.BIN"; without it the file's own name is used.
    /// </summary>
    public X16Test SdCardFile(string filename, string? sdCardPath = null) =>
        SdCardFile(sdCardPath ?? Path.GetFileName(filename), ReadFile(filename));

    /// <summary>
    /// Puts these bytes on the SD card as a file.
    /// </summary>
    public X16Test SdCardFile(string sdCardPath, byte[] data)
    {
        _sdCardFiles.Add((sdCardPath.Replace('/', '\\').TrimStart('\\'), data));
        return this;
    }

    /// <summary>
    /// Puts everything in a folder, and the folders in it, on the SD card.
    /// </summary>
    public X16Test SdCardFolder(string folder)
    {
        if (!Directory.Exists(folder))
            TestAssert.Fail($"Folder {folder} not found.");

        foreach (var file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
            SdCardFile(file, Path.GetRelativePath(folder, file));

        return this;
    }

    private static byte[] ReadFile(string filename)
    {
        if (!File.Exists(filename))
            TestAssert.Fail($"{filename} not found.");

        return File.ReadAllBytes(filename);
    }

    /// <summary>
    /// How the run should stop, by default a stp.
    /// </summary>
    public X16Test Expect(Emulator.EmulatorResult result)
    {
        _expected = result;
        return this;
    }

    /// <summary>
    /// Builds the machine and runs it to the first stp (or whatever <see cref="Expect"/> says).
    /// </summary>
    public async Task<X16TestRun> Run()
    {
        CheckSomethingToRun();

        var emulator = new Emulator(new EmulatorOptions { Cpu = CpuName(), ZiModemHostOverride = (_modem ?? new MockZiModemHost()).Exports });

        try
        {
            emulator.EnableWifi = _wifi;
            return await Run(emulator, true);
        }
        catch
        {
            emulator.Dispose(); // there's no run to do it
            throw;
        }
    }

    /// <summary>
    /// Runs in an emulator you already have, as it is, eg to run some more code in the same machine. It's still yours to
    /// dispose of: disposing of the run doesn't. <see cref="Wifi"/> is only for a new emulator, so can't be used with it.
    /// </summary>
    public Task<X16TestRun> Run(Emulator emulator)
    {
        if (_wifi)
            throw new InvalidOperationException("The WiFi card has to be fitted when the emulator is made.");

        CheckSomethingToRun();

        return Run(emulator, false);
    }

    private string CpuName()
    {
        if (_cpu != null)
            return _cpu;

        if (_state?.Saved.CpuName is { } stateCpu)
            return stateCpu;

        if (_snapshotFile != null && ReadSnapshot(_snapshotFile).State.CpuName is { } snapshotCpu)
            return snapshotCpu;

        return Target.Find((_code ?? _templateFiles?[_templateMain] ?? _bootCode ?? "").Split('\n')).Cpu.Name;
    }

    private void CheckSomethingToRun()
    {
        if (_code == null && _templateFiles == null && _state == null && _snapshotFile == null && _bootCode == null)
            throw new InvalidOperationException("Nothing to run: give some code, a state, a snapshot or boot setup code.");
    }

    private async Task<X16TestRun> Run(Emulator emulator, bool ownsEmulator)
    {
        emulator.Brk_Causes_Stop = true;

        var cpu = CpuFactory.GetCpu(emulator.Cpu.Name);
        X16TestNames? names = null;
        MacroAssembler.ProcessResult? template = null;

        if (_boot)
        {
            var rom = X16TestBoot.RequireRom(_romFile);
            X16TestBoot.LoadRom(emulator, rom);

            CompileResult? setup = null;
            if (_bootCode != null)
                (setup, template) = await Compile(_bootCode, _bootTemplate, cpu);

            var program = X16TestBoot.Program(setup);

            // the kernal keeps what it read from the card when it booted, so the test gets the same card
            emulator.RestoreState(await X16TestBoot.Get(emulator, rom, program, _sdCardFiles));
            emulator.LoadSdCard(X16TestBoot.CreateSdCard(program, _sdCardFiles));

            if (setup != null)
                names = new X16TestNames(setup);
        }
        else if (_romFile != null)
            X16TestBoot.LoadRom(emulator, _romFile);

        if (_state != null)
        {
            emulator.RestoreState(_state.Saved);
            names = _state.Names;
        }
        else if (_snapshotFile != null)
        {
            RestoreSnapshot(emulator, _snapshotFile, _romFile != null);
        }

        if (!_boot && _sdCardFiles.Count > 0)
            emulator.LoadSdCard(X16TestBoot.CreateSdCard(null, _sdCardFiles));

        foreach (var (area, address, data) in _loads)
            LoadMemory(emulator, area, address, data);

        foreach (var setup in _setup)
            setup(emulator);

        if (_code != null || _templateFiles != null)
        {
            (var build, template) = _templateFiles != null ?
                await CompileFiles(_templateFiles, _templateMain, cpu) :
                await Compile(_code!, _template, cpu);
            names = new X16TestNames(build);

            var prg = build.Data["Main"].ToArray();
            var address = 0x801;
            for (var i = 2; i < prg.Length; i++) // 2 byte header
                emulator.Memory[address++] = prg[i];

            emulator.Pc = 0x810;
        }

        var run = new X16TestRun(emulator, names, template, ownsEmulator);
        run.RunUntil(_expected);

        return run;
    }

    private static void LoadMemory(Emulator emulator, MemoryAreas area, int address, byte[] data)
    {
        if (area == MemoryAreas.BankedRam && ((address & 0xffff) < 0xa000 || (address & 0xffff) > 0xbfff))
            TestAssert.Fail($"Banked RAM addresses are the bank and $A000-$BFFF, eg $01A000, not ${address:X6}.");

        var start = area == MemoryAreas.BankedRam ? ((address >> 16) & 0xff) * 0x2000 + (address & 0x1fff) : address;

        var memory = area switch
        {
            MemoryAreas.Ram => emulator.Memory,
            MemoryAreas.BankedRam => emulator.RamBank,
            MemoryAreas.Vram => emulator.Vera.Vram,
            MemoryAreas.NVram => emulator.RtcNvram,
            _ => throw new ArgumentOutOfRangeException(nameof(area))
        };

        if (start < 0 || start + data.Length > memory.Length)
            TestAssert.Fail($"{data.Length} bytes at ${address:X} don't fit in {area}.");

        data.CopyTo(memory[start..]);
    }

    private static SnapshotFileContents ReadSnapshot(string filename)
    {
        if (!File.Exists(filename))
            TestAssert.Fail($"Snapshot {filename} not found.");

        using var stream = File.OpenRead(filename);
        return SavedStateFile.Read(stream);
    }

    private static void RestoreSnapshot(Emulator emulator, string filename, bool romGiven)
    {
        var contents = ReadSnapshot(filename);

        if (!emulator.CanRestore(contents.State, out var error))
            TestAssert.Fail($"Snapshot {filename} can't be used: {error}");

        // a state's own code may be in ROM, so the same ROM needs to be there. If none was given, try the usual one.
        if (contents.Info.RomSha256 != null && !SameRom(contents, emulator) && !romGiven && X16TestBoot.FindRom() is string rom)
            X16TestBoot.LoadRom(emulator, rom);

        if (contents.Info.RomSha256 != null && !SameRom(contents, emulator))
            TestAssert.Fail($"Snapshot {filename} was taken with a different ROM to the one loaded. Give its ROM with WithRom().");

        emulator.RestoreState(contents.State);
    }

    private static bool SameRom(SnapshotFileContents contents, Emulator emulator) =>
        string.Equals(contents.Info.RomSha256, emulator.RomHash(), StringComparison.OrdinalIgnoreCase);

    private static async Task<(CompileResult Build, MacroAssembler.ProcessResult? Template)> Compile(string code, bool template, ICpu cpu)
    {
        if (!template)
            return (await Compile(new StaticTextFile(code, "unittest.bmasm"), cpu), null);

        var source = new StaticTextFile(code, Path.Combine(Directory.GetCurrentDirectory(), "unittest.bmasm"));
        var result = await X16TestTemplate.Build(source, "unittest.bmasm", new TemplateOptions(), new NullLogger(), cpu);

        return (await Compile(result, cpu), result);
    }

    private static async Task<(CompileResult Build, MacroAssembler.ProcessResult? Template)> CompileFiles(IReadOnlyDictionary<string, string> files, string main, ICpu cpu)
    {
        var result = await X16TestTemplate.Build(files, main, null, cpu);

        return (await Compile(result, cpu), result);
    }

    private static Task<CompileResult> Compile(SourceFileBase source, ICpu cpu) =>
        new Compiler.Compiler(new Project { Code = source, Target = Target.Find(source.Content, cpu) }, new(), new NullLogger()).Compile();
}

/// <summary>
/// The machine as it was at the end of a run, with the names from its build, to start other tests from. It doesn't
/// change if the run it came from carries on.
/// </summary>
public sealed class X16TestState
{
    internal SavedState Saved { get; }
    internal X16TestNames? Names { get; }

    internal X16TestState(SavedState saved, X16TestNames? names)
    {
        Saved = saved;
        Names = names;
    }

    public ushort Pc => Saved.Pc;
    public ulong Clock => Saved.Clock;
}

/// <summary>
/// A run of an <see cref="X16Test"/>: the emulator, stopped, the names from the build and a snapshot of the machine
/// from before the run, for <see cref="Compare"/>. Dispose of it when the test's done, as the emulator's memory isn't
/// the garbage collector's to free.
/// </summary>
public sealed class X16TestRun : IDisposable
{
    private static readonly ConditionalWeakTable<SnapshotResultTest, X16TestRun> _comparisons = new();

    private readonly bool _ownsEmulator;

    public Emulator Emulator { get; }

    /// <summary>
    /// The machine before the last run, what <see cref="Compare"/> compares with.
    /// </summary>
    public Snapshot.Snapshot Snapshot { get; }

    /// <summary>
    /// The build the names come from, if there was one.
    /// </summary>
    public CompileResult? Build => Names?.Build;

    /// <summary>
    /// What the template engine made of the code, if it was used.
    /// </summary>
    public MacroAssembler.ProcessResult? Template { get; }

    internal X16TestNames? Names { get; }

    internal X16TestRun(Emulator emulator, X16TestNames? names, MacroAssembler.ProcessResult? template, bool ownsEmulator)
    {
        _ownsEmulator = ownsEmulator;
        Emulator = emulator;
        Names = names;
        Template = template;
        Snapshot = emulator.Snapshot();
    }

    public void Dispose()
    {
        if (_ownsEmulator)
            Emulator.Dispose();
    }

    /// <summary>
    /// Carries on to the next stp (or result), with the comparison starting from here.
    /// </summary>
    public X16TestRun Run(Emulator.EmulatorResult expected = Emulator.EmulatorResult.DebugOpCode)
    {
        Snapshot.Snap();
        RunUntil(expected);
        return this;
    }

    /// <summary>
    /// Carries on for this many frames, eg to let a game's own loop run, with the comparison starting from here.
    /// </summary>
    public X16TestRun RunFrames(int frames)
    {
        if (frames < 1)
            throw new ArgumentOutOfRangeException(nameof(frames));

        Snapshot.Snap();
        Emulator.Vera.Frame_Count_Breakpoint = Emulator.Vera.Frame_Count + (uint)frames;

        try
        {
            RunUntil(Emulator.EmulatorResult.Breakpoint, $"before {frames} frame{(frames == 1 ? "" : "s")} had run");
        }
        finally
        {
            Emulator.Vera.Frame_Count_Breakpoint = 0;
        }

        return this;
    }

    /// <summary>
    /// Carries on until the CPU gets to a name from the build, eg a label, with the comparison starting from here.
    /// </summary>
    public X16TestRun RunTo(string name) => RunTo(Address(name), $"'{name}'");

    /// <summary>
    /// Carries on until the CPU gets to an address in the first 40K of RAM, with the comparison starting from here.
    /// </summary>
    public X16TestRun RunTo(int address) => RunTo(address, $"${address:X4}");

    private X16TestRun RunTo(int address, string description)
    {
        if (address < 0 || address >= 0xa000)
            TestAssert.Fail($"RunTo can only stop in $0000-$9FFF, not ${address:X4} ({description}).");

        Snapshot.Snap();
        var previous = Emulator.Breakpoints[address];
        Emulator.Breakpoints[address] = 1;

        try
        {
            RunUntil(Emulator.EmulatorResult.Breakpoint, $"before getting to {description}");
        }
        finally
        {
            Emulator.Breakpoints[address] = previous;
        }

        return this;
    }

    internal void RunUntil(Emulator.EmulatorResult expected, string? what = null)
    {
        var result = Emulator.EmulateWithTimeout();

        if (result != expected)
            TestAssert.Fail(what == null ?
                $"The run stopped with {result} at ${Emulator.Pc:X4}, not {expected}." :
                $"The run stopped with {result} at ${Emulator.Pc:X4}, {what}.");
    }

    /// <summary>
    /// What's changed since before the last run. As the snapshot extensions, with names as well.
    /// </summary>
    public SnapshotResultTest Compare()
    {
        var result = Snapshot.Compare();
        _comparisons.AddOrUpdate(result, this);
        return result;
    }

    internal static X16TestRun? For(SnapshotResultTest comparison) =>
        _comparisons.TryGetValue(comparison, out var run) ? run : null;

    /// <summary>
    /// The machine as it is now, with the build's names, to start other tests from.
    /// </summary>
    public X16TestState SaveState() => new(Emulator.SaveState(), Names);

    /// <summary>
    /// Saves the machine as a .x16snap, eg to look at in the debugger when a test fails.
    /// </summary>
    public void SaveToFile(string filename, string name = "Test")
    {
        var info = new SnapshotFileInfo
        {
            Name = name,
            Created = DateTime.Now,
            BeamX = Emulator.Vera.Beam_X,
            BeamY = Emulator.Vera.Beam_Y,
            RomSha256 = Emulator.RomHash()
        };

        var folder = Path.GetDirectoryName(Path.GetFullPath(filename));
        if (folder != null)
            Directory.CreateDirectory(folder);

        using var stream = File.Create(filename);
        SavedStateFile.Write(stream, Emulator.SaveState(), info);
    }

    /// <summary>
    /// The value of a name from the build, eg a label's or variable's address, or a constant.
    /// </summary>
    public int Address(string name) => RequireNames(name).Value(name);

    /// <summary>
    /// Works out an expression with the build's names, eg "table + 2".
    /// </summary>
    public int Evaluate(string expression) => RequireNames(expression).Evaluate(expression);

    /// <summary>
    /// The byte at a name's address, in the 64K the CPU sees.
    /// </summary>
    public byte Byte(string name) => Emulator.Memory[Address(name) & 0xffff];

    /// <summary>
    /// The two bytes at a name's address, low byte first.
    /// </summary>
    public ushort Word(string name)
    {
        var address = Address(name) & 0xffff;
        return (ushort)(Emulator.Memory[address] + (Emulator.Memory[(address + 1) & 0xffff] << 8));
    }

    private X16TestNames RequireNames(string name) =>
        Names ?? throw new AssertFailedException($"Can't look up '{name}': this run has no build to take names from.");
}

/// <summary>
/// The names from a build, looked up as the debugger does: everything, public or private. A name can be given in
/// full (App:Main:counter) or from any scope down (counter, player:x), as long as only one name ends that way.
/// </summary>
internal sealed class X16TestNames
{
    private static readonly Regex _identifier = new(@"(?<![\$\w:])[A-Za-z_][A-Za-z0-9_]*(?::[A-Za-z_][A-Za-z0-9_]*)*", RegexOptions.Compiled);

    private readonly List<(string Name, int Value)> _names;

    public CompileResult Build { get; }

    public X16TestNames(CompileResult build)
    {
        Build = build;
        _names = build.State.Globals.GetChildVariables("App").Select(i => (i.Name, i.Value.Value)).ToList();
    }

    public int Value(string name)
    {
        if (TryValue(name, out var value, out var error))
            return value;

        // not one of the build's own, but it may be the machine's, eg RAM_BANK
        try
        {
            var state = Build.State;
            var (result, requiresRecalc) = state.Evaluator.Evaluate(name, new SourceFilePosition(), state.Globals, 0, true);
            if (!requiresRecalc)
                return result;
        }
        catch (Exception e) when (e is not AssertFailedException)
        {
        }

        throw new AssertFailedException(error);
    }

    private bool TryValue(string name, out int value, out string error)
    {
        value = 0;
        error = "";

        var exact = _names.Where(i => i.Name == name).ToList();
        var matches = exact.Count > 0 ? exact : _names.Where(i => i.Name.EndsWith(":" + name, StringComparison.Ordinal)).ToList();

        if (matches.Count == 1)
        {
            value = matches[0].Value;
            return true;
        }

        if (matches.Count > 1)
        {
            error = $"'{name}' could be any of {string.Join(", ", matches.Select(i => i.Name))}. Give more of it.";
            return false;
        }

        error = $"'{name}' isn't a name in the build.";
        return false;
    }

    /// <summary>
    /// Works out an expression, putting in the build's names first.
    /// </summary>
    public int Evaluate(string expression)
    {
        string? missing = null;

        var replaced = _identifier.Replace(expression, m =>
        {
            if (TryValue(m.Value, out var value, out var error))
                return value.ToString();

            missing ??= error;
            return m.Value;
        });

        var state = Build.State;

        (int Result, bool RequiresRecalc) result;
        try
        {
            result = state.Evaluator.Evaluate(replaced, new SourceFilePosition(), state.Globals, 0, true);
        }
        catch (Exception e) when (e is not AssertFailedException)
        {
            throw new AssertFailedException($"Can't work out '{expression}': {missing ?? e.Message}");
        }

        if (result.RequiresRecalc)
            throw new AssertFailedException($"Can't work out '{expression}': {missing ?? "it needs names the build doesn't have."}");

        return result.Result;
    }
}

/// <summary>
/// Snapshot checks by name, for a comparison from <see cref="X16TestRun.Compare"/>. A name in $A000-$BFFF is in
/// banked RAM, in the bank selected now.
/// </summary>
public static class X16TestCompareExtensions
{
    public static SnapshotResultTest Is(this SnapshotResultTest snapshot, string name, int value)
    {
        var (area, address) = Locate(snapshot, name, 0);
        return snapshot.Is(area, address, value);
    }

    public static SnapshotResultTest Is(this SnapshotResultTest snapshot, string name, IEnumerable<byte> values)
    {
        var (area, address) = Locate(snapshot, name, 0);
        return snapshot.Is(area, address, values);
    }

    /// <summary>
    /// The two bytes at the name are this value, low byte first.
    /// </summary>
    public static SnapshotResultTest IsWord(this SnapshotResultTest snapshot, string name, int value) =>
        snapshot.Is(name, new[] { (byte)(value & 0xff), (byte)((value >> 8) & 0xff) });

    /// <summary>
    /// The bytes from the name on can change, without checking what they become.
    /// </summary>
    public static SnapshotResultTest CanChange(this SnapshotResultTest snapshot, string name, int length = 1)
    {
        var (area, address) = Locate(snapshot, name, 0);
        return length == 1 ? snapshot.CanChange(area, address) : snapshot.CanChange(area, address, address + length - 1);
    }

    private static (MemoryAreas Area, int Address) Locate(SnapshotResultTest snapshot, string name, int offset)
    {
        var run = X16TestRun.For(snapshot) ??
            throw new AssertFailedException($"Can't look up '{name}': this comparison didn't come from an X16TestRun.");

        var address = (run.Address(name) + offset) & 0xffff;

        if (address >= 0xa000 && address < 0xc000)
            return (MemoryAreas.BankedRam, (run.Emulator.Memory[0] << 16) + address);

        return (MemoryAreas.Ram, address);
    }
}
