namespace BitMagic.X16Emulator.Tests.Opcodes65816.SingleStep;

/// <summary>
/// Runs the suite's tests, one after another in the same emulator. They're for 16MB of RAM, and an X16 only has 64K with some
/// of it io and ROM, so not all of them can be: see <see cref="CanRun"/>.
/// </summary>
public sealed class SingleStepRunner : IDisposable
{
    private const int IoStart = 0x9f00;
    private const int RamBankStart = 0xa000;
    private const int RomStart = 0xc000;

    private readonly Emulator _emulator = new(new EmulatorOptions
    {
        Cpu = "WDC65c816",
        HistorySize = 16,
        ZiModemHostOverride = new MockZiModemHost().Exports
    });

    private readonly Cpu65816 _cpu;

    public SingleStepRunner()
    {
        _cpu = (Cpu65816)_emulator.Cpu;
        _emulator.Headless = true;
        _emulator.Stepping = true;
    }

    /// <summary>
    /// Whether an X16 can run it. Not if it uses io or the bank registers, two addresses that are the same one without their
    /// banks, or something it's just written where the ROM is, eg the stack over an interrupt vector. Nor if the instruction
    /// itself goes past the end of memory, which the emulator doesn't wrap.
    /// </summary>
    public static bool CanRun(SingleStepTest test)
    {
        if (test.Initial.Pc > 0xfffc)
            return false;

        var used = new Dictionary<int, int>();
        foreach (var address in test.Addresses())
        {
            var folded = address & 0xffff;
            if (folded is < 2 or (>= IoStart and < RamBankStart))
                return false;

            if (!used.TryAdd(folded, address) && used[folded] != address)
                return false;
        }

        return !test.ReadsAfterWrite().Any(i => (i & 0xffff) >= RomStart);
    }

    /// <summary>What went wrong, or null.</summary>
    public string? Run(SingleStepTest test)
    {
        var initial = test.Initial;
        var final = test.Final;

        foreach (var i in initial.Ram)
            Memory(i[0] & 0xffff) = (byte)i[1];

        _cpu.Pc = (uint)initial.Pc;
        _cpu.StackPointer = (uint)initial.S;
        _cpu.A = (uint)initial.A;
        _cpu.X = (uint)initial.X;
        _cpu.Y = (uint)initial.Y;
        _cpu.D = (uint)initial.D;
        _cpu.Dbr = (uint)initial.Dbr;
        _cpu.Pbr = (uint)initial.Pbr;
        _cpu.Emulation = initial.E != 0;
        foreach (var flag in _cpu.Flags)
            flag.Set((initial.P & (1 << flag.Bit)) != 0);

        _emulator.CpuWaiting = false;   // the last one can have been a wai

        var clock = _emulator.Clock;
        _emulator.Emulate();

        var errors = new List<string>();
        void Check(string name, int expected, uint actual)
        {
            if (expected != actual)
                errors.Add($"{name} is ${actual:X2}, not ${expected:X2}");
        }

        Check("PC", final.Pc, _cpu.Pc);
        Check("SP", final.S, _cpu.StackPointer);
        Check("A", final.A, _cpu.A);
        Check("X", final.X, _cpu.X);
        Check("Y", final.Y, _cpu.Y);
        Check("D", final.D, _cpu.D);
        Check("DBR", final.Dbr, _cpu.Dbr);
        Check("PBR", final.Pbr, _cpu.Pbr);
        Check("E", final.E, _cpu.Emulation ? 1u : 0);

        var status = _cpu.Flags.Aggregate(0u, (i, flag) => flag.Get() ? i | (1u << flag.Bit) : i);
        if (final.P != status)
            errors.Add($"P is {_cpu.FlagsText()}, not {_cpu.FlagsText((uint)final.P)}");

        if (_emulator.Clock - clock != (ulong)test.CycleCount)
            errors.Add($"it took {_emulator.Clock - clock} cycles, not {test.CycleCount}");

        // ROM should be as it was, whatever was written to it
        var initialRam = initial.Ram.ToDictionary(i => i[0], i => i[1]);
        foreach (var i in final.Ram)
        {
            var address = i[0] & 0xffff;
            if (address < RomStart)
                Check($"${address:X4}", i[1], Memory(address));
            else if (initialRam.TryGetValue(i[0], out var before))
                Check($"${address:X4}, which is ROM,", before, Memory(address));
        }

        return errors.Count == 0 ? null : string.Join(", ", errors);
    }

    // both banks are 0, and the core copies them to and from memory as it starts and stops
    private ref byte Memory(int address)
    {
        if (address >= RomStart)
            return ref _emulator.RomBank[address - RomStart];
        if (address >= RamBankStart)
            return ref _emulator.RamBank[address - RamBankStart];
        return ref _emulator.Memory[address];
    }

    public void Dispose() => _emulator.Dispose();
}
