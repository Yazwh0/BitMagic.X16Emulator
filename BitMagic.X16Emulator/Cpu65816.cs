using System.Runtime.InteropServices;

namespace BitMagic.X16Emulator;

/// <summary>
/// The 65816. It starts in emulation mode, as it does after a reset.
/// </summary>
public sealed unsafe class Cpu65816 : EmulatorCpu
{
    /// <summary>cpu_65816 in Cpu_65816_State.asm, which this has to match.</summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct Registers65816
    {
        public ushort Pc;
        public ushort StackPointer;
        public ushort A;
        public ushort X;
        public ushort Y;
        public ushort D;
        public byte Dbr;
        public byte Pbr;
        public byte P;
        public byte Emulation;

        // the core works these out when it starts, so they aren't part of StateData
        public ulong Opcodes;
        public ulong DirectClock;

        // set by the debugger, so not part of it either
        public byte CheckNeeds;
    }

    private const byte FlagNegative = 0x80;
    private const byte FlagOverflow = 0x40;
    private const byte FlagMemory = 0x20;
    private const byte FlagIndex = 0x10;
    private const byte FlagDecimal = 0x08;
    private const byte FlagInterruptDisable = 0x04;
    private const byte FlagZero = 0x02;
    private const byte FlagCarry = 0x01;

    // native memory, as the core keeps a pointer to it
    private readonly Registers65816* _state;

    internal Cpu65816()
    {
        _state = (Registers65816*)NativeMemory.AllocZeroed((nuint)sizeof(Registers65816));
        _state->StackPointer = 0x1fd; // as the 65C02
        _state->Emulation = 1;
        _state->P = FlagMemory | FlagIndex;

        Registers =
        [
            new("A", 16, () => A, value => A = value) { GetSize = () => Memory8Bit ? 8 : 16 },
            new("B", 8, () => A >> 8, value => A = (A & 0xff) | (value & 0xff) << 8) { IsPart = true },
            new("X", 16, () => X, value => X = value) { GetSize = () => Index8Bit ? 8 : 16 },
            new("Y", 16, () => Y, value => Y = value) { GetSize = () => Index8Bit ? 8 : 16 },
            new("PC", 16, () => Pc, value => Pc = value),
            new("SP", 16, () => StackPointer, value => StackPointer = value),
            new("D", 16, () => D, value => D = value),
            new("DBR", 8, () => Dbr, value => Dbr = value),
            new("PBR", 8, () => Pbr, value => Pbr = value),
            new("E", 1, () => Emulation ? 1u : 0, value => Emulation = value != 0)
        ];

        Flags =
        [
            new("Negative", 'N', 7, () => Negative, value => Negative = value),
            new("Overflow", 'V', 6, () => Overflow, value => Overflow = value),
            new("Memory8Bit", 'M', 5, () => Memory8Bit, value => Memory8Bit = value),
            new("Index8Bit", 'X', 4, () => Index8Bit, value => Index8Bit = value),
            new("Decimal", 'D', 3, () => Decimal, value => Decimal = value),
            // spelt as the 65C02's is
            new("Interupt", 'I', 2, () => InterruptDisable, value => InterruptDisable = value),
            new("Zero", 'Z', 1, () => Zero, value => Zero = value),
            new("Carry", 'C', 0, () => Carry, value => Carry = value)
        ];
    }

    internal const string Name65816 = "WDC65c816";
    internal const string StateName65816 = "cpu_65816";

    public override string Name => Name65816;
    public override IReadOnlyList<CpuRegister> Registers { get; }
    public override IReadOnlyList<CpuFlag> Flags { get; }
    public override string Mode => Emulation ? "Emulation" : $"Native, A {(Memory8Bit ? 8 : 16)} bit, X/Y {(Index8Bit ? 8 : 16)} bit";
    public override IReadOnlyList<CpuRegisterValue> HistoryRegisters(in EmulatorHistory entry)
    {
        var index = (entry.Flags & FlagIndex) != 0 ? 8 : 16;

        return
        [
            (entry.Flags & FlagMemory) != 0 ? new("A", entry.A, 8) : new("A", (uint)(entry.A | entry.AHigh << 8), 16),
            new("B", entry.AHigh, 8),
            new("X", (uint)(entry.X | entry.XHigh << 8), index),
            new("Y", (uint)(entry.Y | entry.YHigh << 8), index),
            new("SP", (uint)(entry.SP | entry.SPHigh << 8), 16),
            new("D", entry.D, 16),
            new("DBR", entry.Dbr, 8),
            new("PBR", entry.Pbr, 8),
            new("E", entry.Emulation, 1)
        ];
    }

    public override uint Pc { get => _state->Pc; set => _state->Pc = (ushort)value; }
    /// <summary>All 16 bits. In emulation mode the high half is always 1.</summary>
    public override uint StackPointer { get => _state->StackPointer; set => _state->StackPointer = (ushort)value; }
    /// <summary>All 16 bits, whatever size the accumulator is.</summary>
    public override uint A { get => _state->A; set => _state->A = (ushort)value; }
    /// <summary>The high half is always 0 if the index registers are 8 bit.</summary>
    public override uint X { get => _state->X; set => _state->X = (ushort)value; }
    /// <summary>The high half is always 0 if the index registers are 8 bit.</summary>
    public override uint Y { get => _state->Y; set => _state->Y = (ushort)value; }

    /// <summary>The direct page: where in memory the zero page instructions use.</summary>
    public uint D { get => _state->D; set => _state->D = (ushort)value; }
    /// <summary>The data bank. It's kept, but every bank is the same memory on an X16.</summary>
    public uint Dbr { get => _state->Dbr; set => _state->Dbr = (byte)value; }
    /// <summary>The program bank. It's kept, but every bank is the same memory on an X16.</summary>
    public uint Pbr { get => _state->Pbr; set => _state->Pbr = (byte)value; }
    /// <summary>In emulation mode, where it's nearly a 65C02 and the registers are always 8 bit.</summary>
    public bool Emulation { get => _state->Emulation != 0; set => _state->Emulation = (byte)(value ? 1 : 0); }

    /// <summary>The M flag: the accumulator and memory are 8 bit.</summary>
    public bool Memory8Bit { get => Flag(FlagMemory); set => SetFlag(FlagMemory, value); }
    /// <summary>The X flag: X and Y are 8 bit.</summary>
    public bool Index8Bit { get => Flag(FlagIndex); set => SetFlag(FlagIndex, value); }

    public override bool Carry { get => Flag(FlagCarry); set => SetFlag(FlagCarry, value); }
    public override bool Zero { get => Flag(FlagZero); set => SetFlag(FlagZero, value); }
    public override bool InterruptDisable { get => Flag(FlagInterruptDisable); set => SetFlag(FlagInterruptDisable, value); }
    public override bool Decimal { get => Flag(FlagDecimal); set => SetFlag(FlagDecimal, value); }
    /// <summary>There isn't one: it's only in the status that emulation mode pushes for a brk. This is always false.</summary>
    public override bool Break { get => false; set { } }
    public override bool Overflow { get => Flag(FlagOverflow); set => SetFlag(FlagOverflow, value); }
    public override bool Negative { get => Flag(FlagNegative); set => SetFlag(FlagNegative, value); }

    private bool Flag(byte flag) => (_state->P & flag) != 0;
    private void SetFlag(byte flag, bool value) => _state->P = (byte)(value ? _state->P | flag : _state->P & ~flag);

    // anywhere, though it's $100 to $1ff in emulation mode
    public override int StackStart => 0;
    public override int StackSize => Emulator.RamSize;
    public override int StackSlot(int up) => Emulation ? 0x100 | ((int)(StackPointer + up) & 0xff) : (int)(StackPointer + up) & 0xffff;
    // there's no knowing where it started if it isn't in page 1, so it's as big as that
    public override int StackEnd => StackPointer >> 8 == 1 ? 0x200 : Math.Min((int)StackPointer + 0x101, StackSize);

    public override Span<byte> StateData => new(_state, (int)Marshal.OffsetOf<Registers65816>(nameof(Registers65816.Opcodes)));

    internal override bool ChecksNeeds { get => _state->CheckNeeds != 0; set => _state->CheckNeeds = (byte)(value ? 1 : 0); }

    internal override uint CoreType => 1;
    internal override string StateName => StateName65816;
    internal override ulong StatePtr => (ulong)_state;
    internal override void Free() => NativeMemory.Free(_state);
}
