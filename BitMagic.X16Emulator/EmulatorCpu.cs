using System.Runtime.InteropServices;

namespace BitMagic.X16Emulator;

/// <summary>
/// A register, for anything that shows or changes registers without knowing which CPU it is. Set ignores any extra bits.
/// </summary>
public sealed record CpuRegister(string Name, int Bits, Func<uint> Get, Action<uint> Set)
{
    /// <summary>How many bits of it the CPU is using, if that changes. eg the 65816's accumulator can be 8 or 16.</summary>
    public Func<int>? GetSize { get; init; }

    /// <summary>It's part of another register, under its own name. eg the high half of the 65816's accumulator is B.</summary>
    public bool IsPart { get; init; }

    public int Size => GetSize?.Invoke() ?? Bits;

    /// <summary>The part of it that the CPU is using. Changing it leaves the rest as it is.</summary>
    public uint Value
    {
        get => Get() & Mask;
        set => Set((Get() & ~Mask) | (value & Mask));
    }

    private uint Mask => (1u << Size) - 1;
}

/// <summary>What a register was when an instruction ran, for the part of it that the CPU was using.</summary>
public readonly record struct CpuRegisterValue(string Name, uint Value, int Bits)
{
    /// <summary>In hex, without a $.</summary>
    public override string ToString() => Value.ToString($"X{(Bits + 3) / 4}");
}

/// <summary>
/// A flag. Bit is where it is in the status register, when that's pushed and in the history, and Letter is its short name.
/// </summary>
public sealed record CpuFlag(string Name, char Letter, int Bit, Func<bool> Get, Action<bool> Set);

/// <summary>
/// The CPU an emulator has: its registers, which the core loads when it starts and saves when it stops. Each CPU has its own
/// state, a Cpu_*_State.asm in the core. It's chosen by EmulatorOptions.Cpu, before anything runs, and doesn't change.
/// </summary>
public abstract class EmulatorCpu
{
    // every CPU the core has, by name, with what its state is called in a snapshot
    private static readonly Dictionary<string, (string StateName, Func<EmulatorCpu> Create)> _cpus = new(StringComparer.OrdinalIgnoreCase)
    {
        [Cpu65c02.Name65c02] = (Cpu65c02.StateName65c02, () => new Cpu65c02()),
        [Cpu65816.Name65816] = (Cpu65816.StateName65816, () => new Cpu65816())
    };

    /// <summary>The names that EmulatorOptions.Cpu can have.</summary>
    public static IEnumerable<string> Names => _cpus.Keys;

    internal static EmulatorCpu Create(string name) => _cpus.TryGetValue(name, out var cpu) ? cpu.Create() :
        throw new ArgumentException($"There's no emulation of a '{name}' CPU. There is of: {string.Join(", ", Names)}.");

    // the CPU a snapshot's from, by the names of what's in it
    internal static string? NameFromState(IEnumerable<string> stateNames) =>
        _cpus.Where(i => stateNames.Contains(i.Value.StateName)).Select(i => i.Key).FirstOrDefault();

    /// <summary>The CPU's name, the same as its ICpu.Name in BitMagic.Cpu, which describes its instructions.</summary>
    public abstract string Name { get; }

    /// <summary>In the order to show them. Not the flags, which are in Flags.</summary>
    public abstract IReadOnlyList<CpuRegister> Registers { get; }

    /// <summary>The mode it's in, in words, or null for a CPU that only has the one.</summary>
    public virtual string? Mode => null;

    /// <summary>The registers in a history entry, always the same ones. Not the PC, which every CPU has.</summary>
    public abstract IReadOnlyList<CpuRegisterValue> HistoryRegisters(in EmulatorHistory entry);

    /// <summary>In the order to show them, high bit first.</summary>
    public abstract IReadOnlyList<CpuFlag> Flags { get; }

    public abstract uint Pc { get; set; }
    public abstract uint StackPointer { get; set; }
    public abstract uint A { get; set; }
    public abstract uint X { get; set; }
    public abstract uint Y { get; set; }

    public abstract bool Carry { get; set; }
    public abstract bool Zero { get; set; }
    public abstract bool InterruptDisable { get; set; }
    public abstract bool Decimal { get; set; }
    public abstract bool Break { get; set; }
    public abstract bool Overflow { get; set; }
    public abstract bool Negative { get; set; }

    /// <summary>The status register, as it's pushed.</summary>
    public byte Status => (byte)Flags.Sum(i => i.Get() ? 1 << i.Bit : 0);

    /// <summary>The addresses its stack can be in, which Emulator.StackInfo and StackBreakpoints are for.</summary>
    public abstract int StackStart { get; }
    public abstract int StackSize { get; }

    /// <summary>
    /// The index in those for this many bytes up the stack. 0 is where the next push will go, so 1 is what was pushed last.
    /// </summary>
    public abstract int StackSlot(int up);

    /// <summary>The index after the last one that could have anything on the stack now.</summary>
    public abstract int StackEnd { get; }

    /// <summary>See Emulator.StopWhenNotAsNeeded. For a CPU with no settings there's nothing to check.</summary>
    internal virtual bool ChecksNeeds { get => false; set { } }

    /// <summary>Its state, as the core has it.</summary>
    public abstract Span<byte> StateData { get; }

    // the core's number for it, CPU_TYPE_* in Cpu.asm
    internal abstract uint CoreType { get; }

    // what its state is called in a snapshot, so don't change it
    internal abstract string StateName { get; }

    internal abstract ulong StatePtr { get; }

    internal abstract void Free();

    /// <summary>The flags as text, eg "[N     ZC]". The status register can come from elsewhere, such as the history.</summary>
    public string FlagsText(uint status)
    {
        Span<char> text = stackalloc char[8];
        text.Fill(' ');
        foreach (var flag in Flags)
            if ((status & (1u << flag.Bit)) != 0)
                text[7 - flag.Bit] = flag.Letter;

        return $"[{text}]";
    }

    /// <summary>The flags now, see FlagsText.</summary>
    public string FlagsText() => FlagsText(Flags.Aggregate(0u, (status, flag) => flag.Get() ? status | (1u << flag.Bit) : status));
}

/// <summary>
/// The 65C02.
/// </summary>
public sealed unsafe class Cpu65c02 : EmulatorCpu
{
    /// <summary>cpu_65c02 in Cpu_65c02_State.asm, which this has to match.</summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct Registers65c02
    {
        public ushort Pc;
        public ushort StackPointer;

        public byte A;
        public byte X;
        public byte Y;

        public byte Decimal;
        public byte BreakFlag;
        public byte Overflow;
        public byte Negative;
        public byte Carry;
        public byte Zero;
        public byte InterruptDisable;
    }

    // native memory, as the core keeps a pointer to it
    private readonly Registers65c02* _state;

    internal Cpu65c02()
    {
        _state = (Registers65c02*)NativeMemory.AllocZeroed((nuint)sizeof(Registers65c02));
        _state->StackPointer = 0x1fd; // apparently

        Registers =
        [
            new("A", 8, () => A, value => A = value),
            new("X", 8, () => X, value => X = value),
            new("Y", 8, () => Y, value => Y = value),
            new("PC", 16, () => Pc, value => Pc = value),
            new("SP", 9, () => StackPointer, value => StackPointer = value)
        ];

        Flags =
        [
            new("Negative", 'N', 7, () => Negative, value => Negative = value),
            new("Overflow", 'V', 6, () => Overflow, value => Overflow = value),
            new("Break", 'B', 4, () => Break, value => Break = value),
            new("Decimal", 'D', 3, () => Decimal, value => Decimal = value),
            // spelt as it always has been in the debugger, as it's used in expressions: CPU.Flags.Interupt
            new("Interupt", 'I', 2, () => InterruptDisable, value => InterruptDisable = value),
            new("Zero", 'Z', 1, () => Zero, value => Zero = value),
            new("Carry", 'C', 0, () => Carry, value => Carry = value)
        ];
    }

    internal const string Name65c02 = "WDC65c02";
    internal const string StateName65c02 = "cpu_65c02";

    public override string Name => Name65c02;
    public override IReadOnlyList<CpuRegister> Registers { get; }
    public override IReadOnlyList<CpuFlag> Flags { get; }
    public override IReadOnlyList<CpuRegisterValue> HistoryRegisters(in EmulatorHistory entry) =>
        [new("A", entry.A, 8), new("X", entry.X, 8), new("Y", entry.Y, 8), new("SP", entry.SP, 8)];

    public override uint Pc { get => _state->Pc; set => _state->Pc = (ushort)value; }
    public override uint StackPointer { get => _state->StackPointer; set => _state->StackPointer = (ushort)value; }
    public override uint A { get => _state->A; set => _state->A = (byte)value; }
    public override uint X { get => _state->X; set => _state->X = (byte)value; }
    public override uint Y { get => _state->Y; set => _state->Y = (byte)value; }

    public override bool Carry { get => _state->Carry != 0; set => _state->Carry = (byte)(value ? 1 : 0); }
    public override bool Zero { get => _state->Zero != 0; set => _state->Zero = (byte)(value ? 1 : 0); }
    public override bool InterruptDisable { get => _state->InterruptDisable != 0; set => _state->InterruptDisable = (byte)(value ? 1 : 0); }
    public override bool Decimal { get => _state->Decimal != 0; set => _state->Decimal = (byte)(value ? 1 : 0); }
    public override bool Break { get => _state->BreakFlag != 0; set => _state->BreakFlag = (byte)(value ? 1 : 0); }
    public override bool Overflow { get => _state->Overflow != 0; set => _state->Overflow = (byte)(value ? 1 : 0); }
    public override bool Negative { get => _state->Negative != 0; set => _state->Negative = (byte)(value ? 1 : 0); }

    public override int StackStart => 0x100;
    public override int StackSize => 0x100;
    public override int StackSlot(int up) => (int)(StackPointer + up) & 0xff;
    public override int StackEnd => StackSize;

    public override Span<byte> StateData => new(_state, sizeof(Registers65c02));

    internal override uint CoreType => 0;
    internal override string StateName => StateName65c02;
    internal override ulong StatePtr => (ulong)_state;
    internal override void Free() => NativeMemory.Free(_state);
}
