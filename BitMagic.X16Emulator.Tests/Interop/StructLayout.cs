using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Interop;

// Regression guard for the layout risk called out in EmulatorCore.h / State.asm's header
// comments: these structs are passed by-value/by-ref straight into hand-written x64 MASM,
// so the CLR's chosen field layout has to exactly match field declaration order with zero
// padding. [StructLayout(Sequential, Pack = 1)] on a fully blittable struct is a hard CLR
// guarantee -- LayoutKind.Auto is the only kind the runtime is free to reorder -- but this
// test exists so a future mistake (a missing attribute, a field that quietly makes the
// struct non-blittable, a copy-pasted struct missing the attribute) fails loudly here
// instead of surfacing as silent memory corruption, e.g. after a .NET SDK upgrade.
[TestClass]
public class StructLayout
{
    private static int UnmanagedSizeOf(Type t) => t.IsPointer ? IntPtr.Size : Marshal.SizeOf(t);

    private static void AssertSequentialPacked<T>() where T : struct
    {
        var type = typeof(T);

        var layout = type.StructLayoutAttribute;
        Assert.IsNotNull(layout, $"{type.Name} is missing [StructLayout] -- it will use LayoutKind.Auto, which the CLR is free to reorder.");
        Assert.AreEqual(LayoutKind.Sequential, layout!.Value, $"{type.Name} must be LayoutKind.Sequential.");
        Assert.AreEqual(1, layout.Pack, $"{type.Name} must be Pack = 1 (no alignment padding).");

        var fields = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.IsTrue(fields.Length > 0, $"{type.Name} has no fields to check.");

        long expectedOffset = 0;
        foreach (var field in fields)
        {
            var actualOffset = Marshal.OffsetOf<T>(field.Name).ToInt64();
            Assert.AreEqual(expectedOffset, actualOffset,
                $"{type.Name}.{field.Name}: expected offset {expectedOffset} (immediately after the previous field -- Pack = 1 allows no padding), but the CLR placed it at {actualOffset}. " +
                "Field order has been reordered relative to the source -- this is the exact failure mode that silently corrupts memory against the hand-written asm/native side.");

            expectedOffset += UnmanagedSizeOf(field.FieldType);
        }

        Assert.AreEqual(expectedOffset, Marshal.SizeOf<T>(),
            $"{type.Name}: total size doesn't match the sum of its fields -- there may be trailing padding the runtime inserted despite Pack = 1.");
    }

    [TestMethod]
    public void EmulatorHistory_LayoutIsSequentialAndPacked() => AssertSequentialPacked<EmulatorHistory>();

    [TestMethod]
    public void PsgVoice_LayoutIsSequentialAndPacked() => AssertSequentialPacked<PsgVoice>();

    [TestMethod]
    public void Sprite_LayoutIsSequentialAndPacked() => AssertSequentialPacked<Sprite>();

    [TestMethod]
    public void ZiModemRegisters_LayoutIsSequentialAndPacked() => AssertSequentialPacked<Emulator.ZiModemRegisters>();

    [TestMethod]
    public void UartRegisters_LayoutIsSequentialAndPacked() => AssertSequentialPacked<Emulator.UartRegisters>();

    [TestMethod]
    public void CpuState_LayoutIsSequentialAndPacked() => AssertSequentialPacked<Emulator.CpuState>();

    [TestMethod]
    public void Registers65c02_LayoutIsSequentialAndPacked() => AssertSequentialPacked<Cpu65c02.Registers65c02>();

    [TestMethod]
    public void Registers65816_LayoutIsSequentialAndPacked() => AssertSequentialPacked<Cpu65816.Registers65816>();

    // the tests above check C# against itself, these check it against the structs in the core's source
    [TestMethod]
    public void CpuState_MatchesTheCore() => AssertMatchesCore<Emulator.CpuState>("State.asm", "state");

    [TestMethod]
    public void Registers65c02_MatchesTheCore() => AssertMatchesCore<Cpu65c02.Registers65c02>("Cpu_65c02_State.asm", "cpu_65c02");

    [TestMethod]
    public void Registers65816_MatchesTheCore() => AssertMatchesCore<Cpu65816.Registers65816>("Cpu_65816_State.asm", "cpu_65816");

    [TestMethod]
    public void EmulatorHistory_MatchesTheCore() => AssertMatchesCore<EmulatorHistory>("Core.asm", "cpu_history");

    // EmulatorCore.h only has the start of the state, up to memory, which the YM2151's wrapper writes through
    [TestMethod]
    public void CpuState_MatchesTheWrapper()
    {
        var header = File.ReadAllText(Path.Combine(CoreFolder(), "EmulatorCore.h"));
        var start = header.IndexOf("struct state", StringComparison.Ordinal);
        var end = header.IndexOf("int8_t* memory;", start, StringComparison.Ordinal);

        var size = header[(header.IndexOf('{', start) + 1)..end].Split('\n')
            .Select(i => i.Split("//")[0].Trim())
            .Where(i => i != "")
            .Sum(i => i.Contains("32_t ") ? 4 : 8);     // the rest are pointers and __int64

        Assert.AreEqual(Marshal.OffsetOf<Emulator.CpuState>(nameof(Emulator.CpuState.MemoryPtr)).ToInt64(), size);
    }

    private static readonly Dictionary<string, int> _asmSizes = new() { ["qword"] = 8, ["dword"] = 4, ["word"] = 2, ["byte"] = 1 };

    // names differ, so it's where each field starts that has to match. C# can have more, for an array written as fields
    private static void AssertMatchesCore<T>(string file, string name) where T : struct
    {
        var offsets = typeof(T).GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
            .Select(i => Marshal.OffsetOf<T>(i.Name).ToInt64())
            .ToHashSet();

        long offset = 0;
        var inStruct = false;
        foreach (var line in File.ReadLines(Path.Combine(CoreFolder(), file)).Select(i => i.Split(';')[0].Trim()))
        {
            if (line.Equals($"{name} struct", StringComparison.OrdinalIgnoreCase))
                inStruct = true;
            else if (line.Equals($"{name} ends", StringComparison.OrdinalIgnoreCase))
                break;
            else if (inStruct && line != "")
            {
                var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                Assert.IsTrue(offsets.Contains(offset), $"{name}.{parts[0]} is at {offset}, {typeof(T).Name} has no field there.");

                var count = parts.Length > 3 && parts[3] == "dup" ? int.Parse(parts[2]) : 1;
                offset += _asmSizes[parts[1].ToLowerInvariant()] * count;
            }
        }

        Assert.AreEqual(offset, Marshal.SizeOf<T>(), $"{typeof(T).Name} and {name} are different sizes.");
    }

    private static string CoreFolder([System.Runtime.CompilerServices.CallerFilePath] string path = "") =>
        Path.Combine(Path.GetDirectoryName(path)!, "..", "..", "X16Emulator", "EmulatorCore");
}
