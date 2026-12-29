using System.Security.Cryptography;
using BitMagic.Compiler;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TestAssert = Microsoft.VisualStudio.TestTools.UnitTesting.Assert;

namespace BitMagic.X16Emulator.TestHelper;

/// <summary>
/// Boots the ROM as a user's program starts: an AUTOBOOT.X16 on the SD card loads and runs BOOT.PRG, which ends in a
/// stp. The machine is saved there, so tests start with the kernal and BASIC set up. Each boot is kept for the test
/// run, and on disk in %LOCALAPPDATA%\BitMagic\test-cache, keyed on the ROM, the emulator build and the program.
/// </summary>
public static class X16TestBoot
{
    public const string RomEnvironmentVariable = "BITMAGIC_ROM";

    /// <summary>
    /// The ROM booted tests use. If not set, BITMAGIC_ROM (a rom.bin, or the folder it's in), then
    /// %LOCALAPPDATA%\BitMagic\rom.bin, where X16E --fetch-rom puts it.
    /// </summary>
    public static string? RomFile { get; set; }

    /// <summary>
    /// Where booted states are kept between test runs. Set to null to not keep them.
    /// </summary>
    public static string? CacheFolder { get; set; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BitMagic", "test-cache");

    /// <summary>
    /// How long a boot can take, in host time.
    /// </summary>
    public static TimeSpan BootTimeout { get; set; } = TimeSpan.FromSeconds(30);

    // 10 SYS 2064, then a stp at $0810. Loaded at $0801.
    internal static readonly byte[] DefaultProgram =
        [0x01, 0x08, 0x0b, 0x08, 0x0a, 0x00, 0x9e, 0x32, 0x30, 0x36, 0x34, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0xdb];

    private static readonly Dictionary<string, SavedState> _booted = new();
    private static readonly SemaphoreSlim _lock = new(1, 1);

    /// <summary>
    /// The ROM to use, or null if there isn't one.
    /// </summary>
    public static string? FindRom()
    {
        if (!string.IsNullOrWhiteSpace(RomFile))
            return RomFile;

        var env = Environment.GetEnvironmentVariable(RomEnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(env))
        {
            if (File.Exists(env))
                return env;

            if (File.Exists(Path.Combine(env, "rom.bin")))
                return Path.Combine(env, "rom.bin");
        }

        var user = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BitMagic", "rom.bin");
        return File.Exists(user) ? user : null;
    }

    /// <summary>
    /// The ROM, or the test is inconclusive saying how to get one.
    /// </summary>
    internal static string RequireRom(string? romFile)
    {
        var rom = romFile ?? FindRom();

        if (rom == null)
            TestAssert.Inconclusive($"This test needs an X16 ROM. Run 'X16E --fetch-rom', set {RomEnvironmentVariable}, or set X16TestBoot.RomFile.");

        if (!File.Exists(rom))
            TestAssert.Fail($"ROM {rom} not found.");

        return rom!;
    }

    /// <summary>
    /// The PRG to boot from a build: its bytes from $0801, with a SYS 2064 put in if the build left $0801 to $080F
    /// empty.
    /// </summary>
    internal static byte[] Program(CompileResult? build)
    {
        if (build == null)
            return DefaultProgram;

        var prg = build.Data["Main"].ToArray();

        if (prg.Length >= DefaultProgram.Length - 1 && prg.Skip(2).Take(15).All(i => i == 0))
            Array.Copy(DefaultProgram, 0, prg, 0, DefaultProgram.Length - 1);

        return prg;
    }

    /// <summary>
    /// The machine booted with this ROM and program, stopped at the program's first stp.
    /// </summary>
    internal static async Task<SavedState> Get(Emulator emulator, string romFile, byte[] program, IReadOnlyList<(string Path, byte[] Data)> sdCardFiles)
    {
        var cpu = emulator.Cpu.Name;
        var key = Key(cpu, romFile, program, sdCardFiles);

        await _lock.WaitAsync();
        try
        {
            if (_booted.TryGetValue(key, out var saved))
                return saved;

            saved = FromCache(emulator, key) ?? Boot(cpu, romFile, program, sdCardFiles, key);
            _booted[key] = saved;
            return saved;
        }
        finally
        {
            _lock.Release();
        }
    }

    internal static void LoadRom(Emulator emulator, string filename)
    {
        if (!File.Exists(filename))
            TestAssert.Fail($"ROM {filename} not found.");

        var rom = File.ReadAllBytes(filename);
        for (var i = 0; i < rom.Length && i < Emulator.RomSize; i++)
            emulator.RomBank[i] = rom[i];
    }

    // the emulator's own build is part of the key, as a saved state is only good for the build that saved it
    private static string Key(string cpu, string romFile, byte[] program, IReadOnlyList<(string Path, byte[] Data)> sdCardFiles)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

        hash.AppendData(typeof(Emulator).Assembly.ManifestModule.ModuleVersionId.ToByteArray());
        hash.AppendData(System.Text.Encoding.UTF8.GetBytes(cpu));
        hash.AppendData(SHA256.HashData(File.ReadAllBytes(romFile)));
        hash.AppendData(SHA256.HashData(program));

        foreach (var (path, data) in sdCardFiles)
        {
            hash.AppendData(System.Text.Encoding.UTF8.GetBytes(path.ToUpperInvariant()));
            hash.AppendData(SHA256.HashData(data));
        }

        return Convert.ToHexString(hash.GetHashAndReset())[..32].ToLowerInvariant();
    }

    /// <summary>
    /// An SD card with BOOT.PRG and its AUTOBOOT.X16 if there's a program, then the files, always in that order so
    /// the card a test gets is laid out as the one it booted from.
    /// </summary>
    internal static SdCard CreateSdCard(byte[]? program, IReadOnlyList<(string Path, byte[] Data)> files)
    {
        var sdCard = new SdCard(16, new NullLogger());

        if (program != null)
        {
            sdCard.WriteFile("BOOT.PRG", program, true);
            sdCard.WriteFile("AUTOBOOT.X16", AutobootCreator.GetAutoboot("BOOT.PRG"), false);
        }

        foreach (var (path, data) in files)
            sdCard.WriteFile(path, data, true);

        return sdCard;
    }

    private static string? CacheFile(string key) => CacheFolder == null ? null : Path.Combine(CacheFolder, $"boot-{key}.x16snap");

    private static SavedState? FromCache(Emulator emulator, string key)
    {
        var file = CacheFile(key);
        if (file == null || !File.Exists(file))
            return null;

        try
        {
            using var stream = File.OpenRead(file);
            var contents = SavedStateFile.Read(stream);
            return emulator.CanRestore(contents.State, out _) ? contents.State : null;
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            return null; // boot again
        }
    }

    private static SavedState Boot(string cpu, string romFile, byte[] program, IReadOnlyList<(string Path, byte[] Data)> sdCardFiles, string key)
    {
        using var sdCard = CreateSdCard(program, sdCardFiles);

        using var emulator = new Emulator(new EmulatorOptions { Cpu = cpu, ZiModemHostOverride = new MockZiModemHost().Exports });
        emulator.Brk_Causes_Stop = true;
        LoadRom(emulator, romFile);
        emulator.LoadSdCard(sdCard);
        emulator.Pc = (ushort)((emulator.RomBank[0x3ffd] << 8) + emulator.RomBank[0x3ffc]);

        var result = emulator.EmulateWithTimeout(BootTimeout);

        if (result != Emulator.EmulatorResult.DebugOpCode)
            TestAssert.Fail($"Booting stopped with {result} at ${emulator.Pc:X4}, before BOOT.PRG's stp.");

        var saved = emulator.SaveState();

        var file = CacheFile(key);
        if (file != null)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                var info = new SnapshotFileInfo
                {
                    Name = "Booted for tests",
                    Created = DateTime.Now,
                    BeamX = emulator.Vera.Beam_X,
                    BeamY = emulator.Vera.Beam_Y,
                    RomSha256 = emulator.RomHash()
                };

                var temp = file + "." + Guid.NewGuid().ToString("N") + ".tmp"; // other test processes may be at it too
                using (var stream = File.Create(temp))
                    SavedStateFile.Write(stream, saved, info);
                File.Move(temp, file, true);

                // each emulator build has its own, so don't let old ones pile up
                foreach (var old in Directory.GetFiles(CacheFolder!, "boot-*.x16snap"))
                    if (File.GetLastWriteTimeUtc(old) < DateTime.UtcNow.AddDays(-14))
                        File.Delete(old);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // only a cache
            }
        }

        return saved;
    }
}
