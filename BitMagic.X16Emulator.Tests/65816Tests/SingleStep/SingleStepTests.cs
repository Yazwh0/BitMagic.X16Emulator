using System.Collections.Concurrent;
using System.IO.Compression;
using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65816.SingleStep;

/// <summary>
/// Runs the public 65816 test suite, https://github.com/SingleStepTests/65816 (MIT, see LICENCE): one instruction from
/// a random state, with what the registers, memory and clock should be after it. There's a test here for each opcode, in
/// emulation and native mode.
///
/// sample.json.gz has 40 of the suite's for each, made by make-sample.mjs. To run all five million, set BITMAGIC_65816_TESTS
/// to the suite's v1 folder. It takes a minute or two.
/// </summary>
[TestClass]
public class SingleStepTests
{
    private static readonly string? _suite = Environment.GetEnvironmentVariable("BITMAGIC_65816_TESTS");

    private static readonly Lazy<ILookup<string, SingleStepTest>> _sample = new(() =>
    {
        using var file = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "65816Tests", "SingleStep", "sample.json.gz"));
        using var json = new GZipStream(file, CompressionMode.Decompress);

        return SingleStepTest.Read(json).ToLookup(i => i.Name[..4]);
    });

    // an emulator takes longer to make than a test does to run
    private static readonly ConcurrentBag<SingleStepRunner> _runners = new();

    [ClassCleanup]
    public static void Cleanup()
    {
        while (_runners.TryTake(out var runner))
            runner.Dispose();
    }

    public static IEnumerable<object[]> Opcodes() => Enumerable.Range(0, 256).Select(i => new object[] { i.ToString("x2") });

    [TestMethod]
    [Timeout(120000)]
    [DynamicData(nameof(Opcodes))]
    public void Emulation(string opcode) => RunTests(opcode, "e");

    [TestMethod]
    [Timeout(120000)]
    [DynamicData(nameof(Opcodes))]
    public void Native(string opcode) => RunTests(opcode, "n");

    private static void RunTests(string opcode, string mode)
    {
        if (!_runners.TryTake(out var runner))
            runner = new SingleStepRunner();

        var run = 0;
        var failed = 0;
        var errors = new List<string>();

        foreach (var test in Tests(opcode, mode).Where(SingleStepRunner.CanRun))
        {
            run++;
            var error = runner.Run(test);
            if (error == null)
                continue;

            failed++;
            if (errors.Count < 5)
                errors.Add($"{test.Name}: {error}");
        }

        _runners.Add(runner);

        Assert.AreNotEqual(0, run, "There were no tests to run");
        Assert.AreEqual(0, failed, $"of {run} failed.{Environment.NewLine}{string.Join(Environment.NewLine, errors)}");
    }

    private static IEnumerable<SingleStepTest> Tests(string opcode, string mode)
    {
        if (_suite == null)
            return _sample.Value[$"{opcode} {mode}"];

        using var file = File.OpenRead(Path.Combine(_suite, $"{opcode}.{mode}.json"));
        return SingleStepTest.Read(file);
    }
}

/// <summary>
/// One of the suite's tests, in its own format. The sample has the number of cycles, rather than what's in each.
/// </summary>
public sealed class SingleStepTest
{
    public sealed class State
    {
        public int Pc { get; set; }
        public int S { get; set; }
        public int P { get; set; }
        public int A { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public int Dbr { get; set; }
        public int D { get; set; }
        public int Pbr { get; set; }
        public int E { get; set; }
        public int[][] Ram { get; set; } = [];
    }

    public string Name { get; set; } = "";
    public State Initial { get; set; } = new();
    public State Final { get; set; } = new();
    public JsonElement Cycles { get; set; }

    /// <summary>Not counting the last for wai and stp, which has nothing on the bus: it's the CPU once it's stopped.</summary>
    public int CycleCount => Cycles.ValueKind == JsonValueKind.Number ? Cycles.GetInt32() :
        Cycles.EnumerateArray().Count(i => i[0].ValueKind == JsonValueKind.Number);

    /// <summary>Every address that's used, as 24 bits. Null cycles are ones with nothing on the bus.</summary>
    public IEnumerable<int> Addresses()
    {
        foreach (var i in Initial.Ram)
            yield return i[0];

        foreach (var i in Final.Ram)
            yield return i[0];

        if (Cycles.ValueKind == JsonValueKind.Array)
            foreach (var i in Cycles.EnumerateArray())
                if (i[0].ValueKind == JsonValueKind.Number)
                    yield return i[0].GetInt32();
    }

    /// <summary>Addresses that are read after they've been written. The sample doesn't have any.</summary>
    public IEnumerable<int> ReadsAfterWrite()
    {
        if (Cycles.ValueKind != JsonValueKind.Array)
            yield break;

        var written = new HashSet<int>();
        foreach (var i in Cycles.EnumerateArray().Where(i => i[0].ValueKind == JsonValueKind.Number))
        {
            var address = i[0].GetInt32();
            if (i[2].GetString()![3] == 'w')
                written.Add(address);
            else if (written.Contains(address))
                yield return address;
        }
    }

    private static readonly JsonSerializerOptions _options = new() { PropertyNameCaseInsensitive = true };

    public static SingleStepTest[] Read(Stream stream) => JsonSerializer.Deserialize<SingleStepTest[]>(stream, _options)!;
}
