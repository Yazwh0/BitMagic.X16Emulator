using BitMagic.Common;
using BitMagic.Cpu;

namespace BitMagic.X16Emulator.Tests.Opcodes65816;

/// <summary>
/// Stopping before an instruction that needs other register sizes from what they are, and keeping what each ran with. See
/// CodeSettings, and Emulator.StopWhenNotAsNeeded.
/// </summary>
[TestClass]
public class SettingsCheck
{
    private static readonly IReadOnlyList<CpuSetting> _settings = new WDC65c816().Settings;

    private static uint Needs(string words, bool kernal = false)
    {
        var settings = CpuSettings.Unknown(_settings);
        foreach (var word in words.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var (setting, value) = CpuSettings.Find(_settings, word)!.Value;
            settings = settings.With(setting, value);
        }

        return CodeSettings.ForNeeds(settings, kernal);
    }

    // a nop, then one that needs something at $811
    private static Task<X16TestRun> Run(Mode mode, uint needs, bool stops, bool check = true, Action<Cpu65816>? registers = null) =>
        Code816.Run(mode, "nop\nlda $30\nsta $32", registers, e =>
        {
            e.StopWhenNotAsNeeded = check;
            e.Breakpoints[0x811] = needs;
        }, expect: stops ? Emulator.EmulatorResult.Breakpoint : Emulator.EmulatorResult.DebugOpCode);

    [TestMethod]
    [DataRow(Mode.A8X8, "a16", true)]
    [DataRow(Mode.A8X8, "a8", false)]
    [DataRow(Mode.A8X8, "i16", true)]
    [DataRow(Mode.A8X8, "a8 i16", true)]
    [DataRow(Mode.A8X8, "a8 i8", false)]
    [DataRow(Mode.A8X8, "", false)]
    [DataRow(Mode.A16X8, "a16", false)]
    [DataRow(Mode.A16X8, "a8", true)]
    [DataRow(Mode.A16X8, "i8", false)]
    [DataRow(Mode.A8X16, "i16", false)]
    [DataRow(Mode.A8X16, "a8 i8", true)]
    [DataRow(Mode.A16X16, "a16 i16", false)]
    [DataRow(Mode.A16X16, "i8", true)]
    [DataRow(Mode.Emulation, "a8 i8", false)]
    [DataRow(Mode.Emulation, "a16", true)]
    public async Task Sizes(Mode mode, string needs, bool stops)
    {
        using var run = await Run(mode, Needs(needs), stops);

        if (!stops)
            return;

        Assert.AreEqual(Emulator.BreakpointSourceType.Settings, run.Emulator.BreakpointSource);
        Assert.AreEqual((0x811u, 2ul), (run.Emulator.Cpu.Pc, run.Emulator.Clock), "It should be before the instruction.");
        Assert.AreEqual(1ul, (ulong)run.Emulator.HistoryPosition, "It hasn't run, so it isn't history.");

        // and carrying on does it
        Assert.AreEqual(Emulator.EmulatorResult.DebugOpCode, run.Emulator.EmulateWithTimeout());
        Assert.AreEqual(0x816u, run.Emulator.Cpu.Pc);
    }

    [TestMethod]
    public async Task IsntCheckedUnlessAsked()
    {
        using var run = await Run(Mode.A8X8, Needs("a16"), stops: false, check: false);
    }

    [TestMethod]
    [DataRow(0x0000, 0x01f0, false)]
    [DataRow(0x0100, 0x01f0, true)]
    [DataRow(0x0000, 0x0200, true)]
    [DataRow(0x0000, 0x5000, true)]
    public async Task Kernal(int direct, int stack, bool stops)
    {
        using var run = await Run(Mode.A8X8, Needs("a8 i8", kernal: true), stops, registers: cpu => (cpu.D, cpu.StackPointer) = ((uint)direct, (uint)stack));
    }

    // a new CPU has to be told as well
    [TestMethod]
    public void IsKept_WhenTheCpuChanges()
    {
        using var emulator = new Emulator(new EmulatorOptions { ZiModemHostOverride = new MockZiModemHost().Exports }) { StopWhenNotAsNeeded = true };
        emulator.SetOptions(new EmulatorOptions { Cpu = "WDC65c816", ZiModemHostOverride = new MockZiModemHost().Exports });
        Assert.IsTrue(emulator.StopWhenNotAsNeeded);

        (emulator.Memory[0x810], emulator.Memory[0x811], emulator.Pc) = (0xea, 0xea, 0x810);
        emulator.Breakpoints[0x811] = Needs("a16");
        Assert.AreEqual(Emulator.EmulatorResult.Breakpoint, emulator.EmulateWithTimeout());
        Assert.AreEqual(Emulator.BreakpointSourceType.Settings, emulator.BreakpointSource);
    }

    [TestMethod]
    [DataRow(Mode.Emulation, "a8 i8")]
    [DataRow(Mode.A8X8, "a8 i8")]
    [DataRow(Mode.A16X8, "a16 i8")]
    [DataRow(Mode.A8X16, "a8 i16")]
    [DataRow(Mode.A16X16, "a16 i16")]
    public async Task KeepsWhatItRanWith(Mode mode, string expected)
    {
        const uint others = 0x0012_3400;
        using var run = await Code816.Run(mode, "nop\nlda $30", setup: e => e.Breakpoints[0x811] = others | Needs("a16"));

        var flags = run.Emulator.Breakpoints[0x811];
        Assert.AreEqual(expected, string.Join(' ', _settings.Select(i => i.Values[CodeSettings.GetRanWith(_settings, flags)![i]!.Value].Word)));
        Assert.AreEqual(others | Needs("a16"), flags & (CodeSettings.NeedsMask | 0xff_ff00), "The rest shouldn't change.");
        Assert.IsNull(CodeSettings.GetRanWith(_settings, run.Emulator.Breakpoints[0x812]), "It's the operand.");
    }
}
