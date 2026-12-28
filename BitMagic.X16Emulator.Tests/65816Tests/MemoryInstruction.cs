using BitMagic.X16Emulator.Snapshot;

namespace BitMagic.X16Emulator.Tests.Opcodes65816;

internal enum MemoryUse
{
    Read,
    Write,
    /// <summary>Reads it, then writes it back changed.</summary>
    Modify
}

/// <summary>What an instruction should have done. Registers that aren't given shouldn't have changed.</summary>
internal sealed class Expected
{
    public int? A { get; init; }
    public int? X { get; init; }
    public int? Y { get; init; }
    /// <summary>All 16 bits of it. An 8 bit instruction leaves the high byte as it was.</summary>
    public int? Memory { get; init; }
    public string Flags { get; init; } = "";
}

/// <summary>
/// An instruction that uses memory, to test with each of its address modes. What it does is the same for all of them, so
/// that's given once, for 8 and 16 bits.
/// </summary>
internal sealed class MemoryInstruction(string name, MemoryUse use)
{
    /// <summary>It's the size of X and Y that matters, rather than A's.</summary>
    public bool Index { get; init; }

    /// <summary>Sets the registers it uses. X and Y are cut to 8 bits if that's their size.</summary>
    public Action<Cpu65816>? Setup { get; init; }

    /// <summary>The 16 bit value that's in memory for it, or that follows the #.</summary>
    public int Memory { get; init; }

    public required Expected With8Bits { get; init; }
    public required Expected With16Bits { get; init; }

    /// <summary>
    /// The registers an address is made from, and where each address mode should end up with them. The modes with a pointer
    /// also have where that should be read from.
    /// </summary>
    private sealed record Situation(string Name, Mode[] Modes, int D, int X, int Y, int Sp, Dictionary<string, (int? Pointer, int Address)> Addresses)
    {
        /// <summary>Reads take another cycle if an index changes the address's page. If the index is 16 bit they always do.</summary>
        public bool IndexCycle { get; init; }
    }

    // what every pointer is, with a bank as some have one
    private const int PointerValue = 0x013480;

    private static readonly Situation[] _situations =
    [
        new("Nothing carries", [Mode.Emulation, Mode.A8X8, Mode.A16X8], D: 0x2000, X: 0x10, Y: 0x20, Sp: 0x01f0, new()
        {
            ["$12"] = (null, 0x2012),
            ["$12,x"] = (null, 0x2022),
            ["$12,y"] = (null, 0x2032),
            ["($12)"] = (0x2012, 0x3480),
            ["[$12]"] = (0x2012, 0x3480),
            ["($12,x)"] = (0x2022, 0x3480),
            ["($12),y"] = (0x2012, 0x34a0),
            ["[$12],y"] = (0x2012, 0x34a0),
            ["$3480"] = (null, 0x3480),
            ["$3480,x"] = (null, 0x3490),
            ["$3480,y"] = (null, 0x34a0),
            ["$013480"] = (null, 0x3480),
            ["$013480,x"] = (null, 0x3490),
            ["$05,s"] = (null, 0x01f5),
            ["($05,s),y"] = (0x01f5, 0x34a0)
        }),

        new("An index crosses a page", [Mode.A8X8, Mode.A16X8], D: 0x2000, X: 0xf0, Y: 0xf1, Sp: 0x01f0, new()
        {
            ["$12"] = (null, 0x2012),
            ["$12,x"] = (null, 0x2102),
            ["$12,y"] = (null, 0x2103),
            ["($12)"] = (0x2012, 0x3480),
            ["[$12]"] = (0x2012, 0x3480),
            ["($12,x)"] = (0x2102, 0x3480),
            ["($12),y"] = (0x2012, 0x3571),
            ["[$12],y"] = (0x2012, 0x3571),
            ["$3480"] = (null, 0x3480),
            ["$3480,x"] = (null, 0x3570),
            ["$3480,y"] = (null, 0x3571),
            ["$013480"] = (null, 0x3480),
            ["$013480,x"] = (null, 0x3570),
            ["$05,s"] = (null, 0x01f5),
            ["($05,s),y"] = (0x01f5, 0x3571)
        }) { IndexCycle = true },

        // as a 65C02, the direct page wraps
        new("An index crosses a page in emulation mode", [Mode.Emulation], D: 0x2000, X: 0xf0, Y: 0xf1, Sp: 0x01f0, new()
        {
            ["$12"] = (null, 0x2012),
            ["$12,x"] = (null, 0x2002),
            ["$12,y"] = (null, 0x2003),
            ["($12)"] = (0x2012, 0x3480),
            ["[$12]"] = (0x2012, 0x3480),
            ["($12,x)"] = (0x2002, 0x3480),
            ["($12),y"] = (0x2012, 0x3571),
            ["[$12],y"] = (0x2012, 0x3571),
            ["$3480"] = (null, 0x3480),
            ["$3480,x"] = (null, 0x3570),
            ["$3480,y"] = (null, 0x3571),
            ["$013480"] = (null, 0x3480),
            ["$013480,x"] = (null, 0x3570),
            ["$05,s"] = (null, 0x01f5),
            ["($05,s),y"] = (0x01f5, 0x3571)
        }) { IndexCycle = true },

        // but not if it doesn't start on a page
        new("Emulation mode with the direct page part way through a page", [Mode.Emulation], D: 0x2034, X: 0xf0, Y: 0xf1, Sp: 0x01f0, new()
        {
            ["$12"] = (null, 0x2046),
            ["$12,x"] = (null, 0x2136),
            ["$12,y"] = (null, 0x2137),
            ["($12)"] = (0x2046, 0x3480),
            ["[$12]"] = (0x2046, 0x3480),
            ["($12,x)"] = (0x2136, 0x3480),
            ["($12),y"] = (0x2046, 0x3571),
            ["[$12],y"] = (0x2046, 0x3571)
        }) { IndexCycle = true },

        new("16 bit index registers, and everything somewhere else", [Mode.A8X16, Mode.A16X16], D: 0x2034, X: 0x1210, Y: 0x2320, Sp: 0x5ff0, new()
        {
            ["$12"] = (null, 0x2046),
            ["$12,x"] = (null, 0x3256),
            ["$12,y"] = (null, 0x4366),
            ["($12)"] = (0x2046, 0x3480),
            ["[$12]"] = (0x2046, 0x3480),
            ["($12,x)"] = (0x3256, 0x3480),
            ["($12),y"] = (0x2046, 0x57a0),
            ["[$12],y"] = (0x2046, 0x57a0),
            ["$3480"] = (null, 0x3480),
            ["$3480,x"] = (null, 0x4690),
            ["$3480,y"] = (null, 0x57a0),
            ["$013480"] = (null, 0x3480),
            ["$013480,x"] = (null, 0x4690),
            ["$05,s"] = (null, 0x5ff5),
            ["($05,s),y"] = (0x5ff5, 0x57a0)
        }) { IndexCycle = true }
    ];

    /// <summary>
    /// Tests an address mode in every situation, with every size of register.
    /// </summary>
    /// <param name="mode">The address mode, written as in the situations, or # for an immediate.</param>
    /// <param name="cycles">With 8 bit registers, the direct page on a page and no page crossed.</param>
    public async Task Test(int opcode, string mode, int cycles)
    {
        foreach (var situation in _situations.Where(i => mode == "#" || i.Addresses.ContainsKey(mode)))
        {
            foreach (var sizes in situation.Modes)
            {
                try
                {
                    await Test(opcode, mode, cycles, situation, sizes);
                }
                catch (Exception e)
                {
                    throw new AssertFailedException($"{name} {mode}, {situation.Name.ToLowerInvariant()}, {sizes}: {e.Message}", e);
                }
            }
        }
    }

    private async Task Test(int opcode, string mode, int cycles, Situation situation, Mode sizes)
    {
        var wide = Index ? sizes.X16() : sizes.A16();
        var expected = wide ? With16Bits : With8Bits;
        var (pointer, address) = mode == "#" ? (null, 0) : situation.Addresses[mode];

        var operand = mode != "#" ? mode : wide ? $"#${Memory:x4}" : $"#${Memory & 0xff:x2}";

        using var run = await Code816.Run(sizes, $"{name} {operand}",
            cpu =>
            {
                (cpu.D, cpu.X, cpu.Y, cpu.StackPointer) = ((uint)situation.D, (uint)situation.X, (uint)situation.Y, (uint)situation.Sp);
                Setup?.Invoke(cpu);

                if (!sizes.X16())
                    (cpu.X, cpu.Y) = (cpu.X & 0xff, cpu.Y & 0xff);
            },
            emulator =>
            {
                if (pointer != null)
                    emulator.Write(pointer.Value, PointerValue & 0xff, (PointerValue >> 8) & 0xff, PointerValue >> 16);

                if (mode != "#")
                    emulator.Write(address, Memory & 0xff, Memory >> 8);
            }, opcode);

        var length = mode switch
        {
            "#" => wide ? 3 : 2,
            _ when mode.StartsWith("$01") => 4,
            _ when mode.StartsWith("$34") => 3,
            _ => 2
        };

        // 16 bits is another byte to read or write, or one of each
        if (wide)
            cycles += use == MemoryUse.Modify ? 2 : 1;

        if (mode.Contains("$12") && (situation.D & 0xff) != 0)
            cycles++;

        if (use == MemoryUse.Read && situation.IndexCycle && mode is "$3480,x" or "$3480,y" or "($12),y")
            cycles++;

        var compare = run.Compare()
            .Flags(expected.Flags)
            .StoppedAt(Code816.Start + length + 1, cycles);

        if (expected.A != null)
            compare.Is(Registers.A, expected.A.Value);
        if (expected.X != null)
            compare.Is(Registers.X, expected.X.Value);
        if (expected.Y != null)
            compare.Is(Registers.Y, expected.Y.Value);
        if (expected.Memory != null)
            compare.IsWord(address, expected.Memory.Value);

        compare.AssertNoOtherChangesExceptIo();
    }
}
