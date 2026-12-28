
using BitMagic.Common;
using BitMagic.Compiler;
using BitMagic.Compiler.Files;
using BitMagic.Cpu;
using BitMagic.Machines;
using BitMagic.X16Emulator;
using BitMagic.X16Emulator.Display;
using BitMagic.X16Emulator.Serializer;
using CommandLine;
using System.Diagnostics;
using System.Text;
using Thread = System.Threading.Thread;
using Timer = System.Threading.Timer;

namespace X16E;

static class Program
{
    private static Thread? EmulatorThread;

    private const string RomEnvironmentVariable = "BITMAGIC_ROM";
    private const ushort CodeStartAddress = 0x810; // where --code starts, after the BASIC stub at 0x801
    // %LOCALAPPDATA%\BitMagic on Windows, $XDG_DATA_HOME/BitMagic or ~/.local/share/BitMagic on Linux.
    // Matches the default destination of fetch-rom.bat / fetch-rom.sh.
    private static string UserRomFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BitMagic");
    private static bool RestartOnStop = false;
    private static readonly AutoResetEvent ContinueEvent = new AutoResetEvent(false);
    private static Emulator Emulator = null!; // assigned in Main() before any use
    private static CommandLineOptions Options = null!; // assigned in Main() before any use

    public class CommandLineOptions
    {
        [Option('p', "prg", Required = false, HelpText = ".prg file to run. It is put on the SD card and run by an AUTOBOOT.X16.")]
        public string PrgFilename { get; set; } = "";

        [Option('r', "rom", Required = false, HelpText = "rom file to load, will look for rom.bin locally, then using the BITMAGIC_ROM environment variable, then in the user's BitMagic folder.")]
        public string RomFilename { get; set; } = "rom.bin";

        [Option("fetch-rom", Required = false, HelpText = "Download the latest ROM into the user's BitMagic folder, then exit.")]
        public bool FetchRom { get; set; } = false;

        [Option('c', "code", Required = false, HelpText = "Code file to compile. Result will be loaded at 0x801.")]
        public string CodeFilename { get; set; } = "";

        [Option('w', "write", Required = false, HelpText = "Write the result of the compilation.")]
        public bool WritePrg { get; set; } = false;

        [Option("warp", Required = false, HelpText = "Run as fast as possible.")]
        public bool Warp { get; set; } = false;

        [Option('s', "sdcard", Required = false, HelpText = "SD Card to attach. Can be a .zip or .gz file, in the form 'name.xxx.zip', where xxx is either BIN or VHD.")]
        public string? SdCardFileName { get; set; }

        [Option("sdcard-size", Required = false, HelpText = "SD Card size in mb if the card is being created by the emulator.")]
        public ulong SdCardSize { get; set; } = 16;

        [Option('d', "sdcard-folder", Required = false, HelpText = "Set the home folder for the SD Card.")]
        public string? SdCardFolder { get; set; }

        [Option("sdcard-synctox16", Required = false, HelpText = "Sync any changes to the home directory to SD Card. Root directory only.")]
        public bool SdCardSyncTo { get; set; } = false;

        [Option("sdcard-syncfromx16", Required = false, HelpText = "Sync any changes to SD Card to the home directory. Root directory only.")]
        public bool SdCardSyncFrom { get; set; } = false;

        [Option('y', "sdcard-sync", Required = false, HelpText = "Sync any changes to SD Card to the home directory, or vice versa. Root directory only. Same as setting --sdcard-synctox16 --sdcard-syncfromx16.")]
        public bool SdCardFullSync { get; set; } = false;

        [Option('f', "sdcard-file", Required = false, HelpText = "File to add to the SD Card root directory. Can add multiple files and use wildcards.")]
        public IEnumerable<string>? SdCardFiles { get; set; }

        [Option("sdcard-write", Required = false, HelpText = "SD Card file to write at the end of emulation. Can be a .zip or .gz file, in the form 'name.xxx.zip', where xxx is either BIN or VHD.")]
        public string? SdCardWrite { get; set; }

        [Option("sdcard-overwrite", Required = false, HelpText = "When writing the SD Card file, it can overwrite.")]
        public bool SdCardOverrwrite { get; set; } = false;


        [Option('u', "sdcard-update", Required = false, HelpText = "Sets 'sdcard-write' to the 'sdcard' parameter and enables overwrite.")]
        public bool SdCardUpdate { get; set; } = false;

        [Option("cart", Required = false, HelpText = "Cartridge file to load as a standard binary file. Can be a .zip or .gz file, in the form 'name.cart.zip'.")]
        public string Cartridge { get; set; } = "";

        [Option("dump", Required = false, HelpText = "Start emulator with the state from a dump file.")]
        public string DumpFile { get; set; } = "";

        [Option("dump-folder", Required = false, HelpText = "Folder to write dump files (Menu + Left Ctrl + S) to.")]
        public string DumpFolder { get; set; } = "";

        [Option("wifi", Required = false, HelpText = "Enable the wifi card at $9fe0.")]
        public bool Wifi { get; set; } = false;

        [Option("fxfixed", Required = false, HelpText = "Make VERA behave like the official emulator where it differs from the hardware: VERA FX, and the palette offset in 1bpp bitmaps.")]
        public bool FxFixed { get; set; } = false;

        [Option("veraflash", Required = false, HelpText = "VERA's SPI flash (2MB, holding its bitstreams) at the start, from a file. Only read: use --veraflash-write to keep what the X16 writes. Without it the flash starts erased.")]
        public string? VeraFlash { get; set; }

        [Option("veraflash-write", Required = false, HelpText = "Where to write VERA's SPI flash, all 2MB, when emulation finishes.")]
        public string? VeraFlashWrite { get; set; }

        [Option("jp1", Required = false, HelpText = "Close VERA's JP1 jumper, which sends VERA's SPI chip select to its flash rather than the SD card.")]
        public bool Jp1 { get; set; } = false;

        [Option("cpu", Required = false, HelpText = "The CPU: 65c02 (the default) or 65c816.")]
        public string? Cpu { get; set; }

        [Option("rtc", Required = false, HelpText = "What the RTC starts at: host (the default), stopped, or a date and time, eg 2026-01-01T12:00:00.")]
        public string Rtc { get; set; } = "host";

        [Option("scale", Required = false, HelpText = "Window scale, e.g. 2 for double size.")]
        public double Scale { get; set; } = 1;

        [Option("mute", Required = false, HelpText = "Don't play audio. Emulation is unaffected.")]
        public bool Mute { get; set; } = false;

        [Option("hotkeys", Required = false, HelpText = "Let the window use Ctrl+Menu key combinations: Ctrl+Menu+S saves a dump, Ctrl+Menu+N presses the NMI button. Off by default, so every key goes to the X16.")]
        public bool HotKeys { get; set; } = false;

        [Option("snapshot-on-stp", Required = false, HelpText = "Run without a window as fast as possible, and save a snapshot (.x16snap) each time the CPU hits a STP, carrying on after each one. Give one file per STP; it exits after the last. Each snapshot has a screen.png of a whole frame drawn from VERA as it was at the STP.")]
        public IEnumerable<string> SnapshotOnStp { get; set; } = [];

        [Option("snapshot-history", Required = false, HelpText = "Include the instruction history in the snapshots saved by --snapshot-on-stp.")]
        public bool SnapshotHistory { get; set; } = false;

        [Option("snapshot-screen-drawn", Required = false, HelpText = "With --snapshot-on-stp, make each snapshot's screen.png the display as the emulator drew it, rather than a whole frame drawn from VERA at the STP. Changes made while the frame was drawn show, and it's torn if the STP is mid-frame.")]
        public bool SnapshotScreenDrawn { get; set; } = false;

        [Option("timeout", Required = false, HelpText = "With --snapshot-on-stp, give up after this many seconds if the snapshots haven't all been saved. Default 60.")]
        public int Timeout { get; set; } = 60;

        [Option("trace-line", Required = false, HelpText = "With --snapshot-on-stp, record the renderers' state for every dot of this line, the last time it's drawn, and write it to --trace-file at the end. For checking VERA's timing against its Verilog. Needs a core built with /p:VeraTrace=true.")]
        public int TraceLine { get; set; } = -1;

        [Option("trace-file", Required = false, HelpText = "Where --trace-line writes its trace.")]
        public string? TraceFile { get; set; }

        //[Option('m', "autorun", Required = false, HelpText = "Automatically run at startup. Ignored if address is specified. NOT YET IMPLEMENTED")]
        public bool AutoRun { get; set; } = false;
    }

    static async Task<int> Main(string[] args)
    {
        Console.WriteLine("BitMagic - X16E");

        var emulator = new Emulator();
        Emulator = emulator;

        ParserResult<CommandLineOptions>? argumentsResult;
        try
        {
            argumentsResult = Parser.Default.ParseArguments<CommandLineOptions>(args);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error processing arguments:");
            Console.WriteLine(ex.Message);
            return 1;
        }

        var options = argumentsResult.Value;
        Options = argumentsResult.Value;

        if (options == null)
        {
            return 1;
        }

        if (options.FetchRom)
        {
            return FetchRom();
        }

        // the code says what it's for, or if it doesn't (or there isn't any) the option does
        Target target;
        try
        {
            var cpu = string.IsNullOrWhiteSpace(options.Cpu) ? null : CpuFactory.GetCpu(options.Cpu);
            var code = string.IsNullOrWhiteSpace(options.CodeFilename) || !File.Exists(options.CodeFilename) ? [] : File.ReadLines(options.CodeFilename);

            target = Target.Find(code, cpu);

            if (cpu != null && cpu.Name != target.Cpu.Name)
            {
                Console.WriteLine($"'{options.CodeFilename}' is for the {target.Cpu.Name}, not the {cpu.Name}.");
                return 1;
            }

            emulator.SetOptions(new EmulatorOptions { Cpu = target.Cpu.Name });
        }
        catch (ArgumentException e)
        {
            Console.WriteLine(e.Message);
            return 1;
        }

        if (options.WritePrg && string.IsNullOrWhiteSpace(options.CodeFilename))
        {
            Console.WriteLine("Cannot have write the result of compilation if no codefile is set.");
            return 1;
        }

        if (!string.IsNullOrWhiteSpace(options.PrgFilename) && !string.IsNullOrWhiteSpace(options.CodeFilename) && !options.WritePrg)
        {
            Console.WriteLine("Cannot have both a prg file and code file set when not outputing the result of compilation");
            return 1;
        }

        var prgLoaded = false;
        string? autobootPrg = null;
        if (!string.IsNullOrWhiteSpace(options.PrgFilename) && string.IsNullOrWhiteSpace(options.CodeFilename) && !options.WritePrg)
        {
            if (!File.Exists(options.PrgFilename))
            {
                Console.WriteLine($"PRG '{options.PrgFilename}' not found.");
                return 2;
            }

            // put on the SD card with an AUTOBOOT.X16 once the card is set up, like X16D
            autobootPrg = options.PrgFilename;
        }

        if (!string.IsNullOrWhiteSpace(options.CodeFilename))
        {
            if (File.Exists(options.CodeFilename))
            {
                Console.WriteLine($"Compiling '{options.CodeFilename}'.");
                var code = await File.ReadAllTextAsync(options.CodeFilename);
                var compiler = new Compiler(new Project { Code = new StaticTextFile(code), Target = target }, new(), new ConsoleLogger());
                try
                {
                    var compileResult = await compiler.Compile();

                    if (compileResult.Warnings.Any())
                    {
                        Console.ForegroundColor = ConsoleColor.Yellow;
                        Console.WriteLine("Warnings:");
                        foreach (var warning in compileResult.Warnings)
                        {
                            Console.WriteLine(warning);
                        }
                        Console.ResetColor();
                    }

                    var prg = compileResult.Data["Main"].ToArray();
                    var destAddress = 0x801;
                    for (var i = 2; i < prg.Length; i++)
                    {
                        emulator.Memory[destAddress++] = prg[i];
                    }

                    if (options.WritePrg)
                    {
                        Console.WriteLine($"Writing to '{options.PrgFilename}'.");
                        await File.WriteAllBytesAsync(options.PrgFilename, prg);
                    }
                    prgLoaded = true;
                }
                catch (Exception e)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("Compile Error:");
                    Console.WriteLine(e.Message);
                    Console.ResetColor();
                    return 2;
                }
            }
            else
            {
                Console.WriteLine($"Code file '{options.PrgFilename}' not found.");
                return 2;
            }
        }

        var rom = options.RomFilename;

        if (rom == null || !File.Exists(rom))
        {
            rom = "rom.bin";
        }

        if (!File.Exists(rom))
        {
            var env = Environment.GetEnvironmentVariable(RomEnvironmentVariable);
            if (!string.IsNullOrWhiteSpace(env))
            {
                rom = env;

                if (!File.Exists(rom))
                {
                    rom = Path.Combine(env, "rom.bin");
                }
            }
        }

        if (!File.Exists(rom))
        {
            rom = Path.Combine(UserRomFolder, "rom.bin");
        }

        if (File.Exists(rom))
        {
            Console.WriteLine($"Loading '{rom}'.");
            var romData = await File.ReadAllBytesAsync(rom);
            for (var i = 0; i < romData.Length; i++)
            {
                emulator.RomBank[i] = romData[i];
            }
        }
        else
        {
            Console.WriteLine($"ROM '{rom}' not found.");
            Console.WriteLine("Run with --fetch-rom to download the latest ROM.");
            return 2;
        }

        if (!string.IsNullOrWhiteSpace(options.Cartridge))
        {
            Console.Write($"Loading Cartridge '{options.Cartridge}'... ");
            var result = emulator.LoadCartridge(options.Cartridge);
            if (result.Result == CartridgeHelperExtension.LoadCartridgeResultCode.Ok)
                Console.WriteLine("Done.");
            else
            {
                Console.WriteLine("Error.");
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(result.Result switch
                {
                    CartridgeHelperExtension.LoadCartridgeResultCode.FileNotFound => "*** File not found.",
                    CartridgeHelperExtension.LoadCartridgeResultCode.FileTooBig => "*** File too big.",
                    _ => "*** Unknown error."
                });
                Console.ResetColor();
            }
        }

        if (prgLoaded)
            emulator.Pc = CodeStartAddress;
        else
        {
            emulator.Pc = (ushort)((emulator.RomBank[0x3ffd] << 8) + emulator.RomBank[0x3ffc]);
            if (options.AutoRun)
            {
                emulator.SmcBuffer.KeyDown(Silk.NET.Input.Key.R);
                emulator.SmcBuffer.KeyUp(Silk.NET.Input.Key.R);
                emulator.SmcBuffer.KeyDown(Silk.NET.Input.Key.U);
                emulator.SmcBuffer.KeyUp(Silk.NET.Input.Key.U);
                emulator.SmcBuffer.KeyDown(Silk.NET.Input.Key.N);
                emulator.SmcBuffer.KeyUp(Silk.NET.Input.Key.N);
                emulator.SmcBuffer.KeyDown(Silk.NET.Input.Key.Enter);
                emulator.SmcBuffer.KeyUp(Silk.NET.Input.Key.Enter);
            }
        }

        if (!string.IsNullOrWhiteSpace(options.DumpFile))
        {
            Console.Write($"Loading Dumpfile '{options.DumpFile}'... ");
            if (!File.Exists(options.DumpFile))
            {
                Console.WriteLine("Error.");
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"Dump file '{options.DumpFile}' not found.");
                Console.ResetColor();
            }
            else
            {
                using var fileStream = new FileStream(options.DumpFile, FileMode.Open, FileAccess.Read);
                var (data, _) = SdCardImageHelper.ReadFile(options.DumpFile, fileStream); // decompresses if necessary
                emulator.Deserialize(data);
                emulator.Control = Control.Run;
                Console.WriteLine("Done.");
            }
        }

        emulator.Control = Control.Paused; // window load start the emulator

        if (options.Warp)
            emulator.FrameControl = FrameControl.Run;
        else
            emulator.FrameControl = FrameControl.Synced;

        emulator.Brk_Causes_Stop = false;
        emulator.EnableWifi = options.Wifi;
        emulator.FxFixed = options.FxFixed;
        emulator.VeraFlashJp1 = options.Jp1;
        if (!string.IsNullOrWhiteSpace(options.VeraFlash))
            emulator.LoadVeraFlash(options.VeraFlash);
        emulator.StartRtc(options.Rtc);
        emulator.WindowScale = options.Scale;
        emulator.MuteAudio = options.Mute;
        emulator.HotKeys = options.HotKeys;

        SdCard sdCard = string.IsNullOrEmpty(options.SdCardFileName) ? new SdCard(options.SdCardSize, new ConsoleLogger()) : new SdCard(options.SdCardFileName , new ConsoleLogger());

        emulator.LoadSdCard(sdCard);

        // set syncing options
        if (options.SdCardFullSync)
        {
            options.SdCardSyncFrom = true;
            options.SdCardSyncTo = true;
        }

        // create the sdcard
        if (!string.IsNullOrWhiteSpace(options.SdCardFolder))
        {
            emulator.SdCard!.SetHomeDirectory(options.SdCardFolder, options.SdCardSyncTo, true);
        }

        // add files after directories.
        if (options.SdCardFiles != null)
        {
            foreach (var file in options.SdCardFiles)
            {
                sdCard.AddFiles(file, "\\", true);
            }
        }

        if (autobootPrg != null)
        {
            // upper case, lower case ascii in the LOAD line would be PETSCII graphics characters. The card is case insensitive.
            var prgName = Path.GetFileName(autobootPrg).ToUpperInvariant();
            sdCard.WriteFile(prgName, await File.ReadAllBytesAsync(autobootPrg), true);

            Console.Write($"Adding AUTOBOOT.X16 for '{prgName}'... ");
            if (sdCard.FileSystem.FileExists("AUTOBOOT.X16"))
            {
                Console.WriteLine("Error. File already exists.");
            }
            else
            {
                sdCard.WriteFile("AUTOBOOT.X16", AutobootCreator.GetAutoboot(prgName), false);
                Console.WriteLine("Done.");
            }
        }

        if (options.SdCardUpdate)
        {
            if (!string.IsNullOrEmpty(options.SdCardFileName))
            {
                options.SdCardWrite = options.SdCardFileName;
                options.SdCardOverrwrite = true;
            }
            else
            {
                Console.WriteLine("Cannot set `update source SD Card` when the source SD Card is not set. Use with --sdcard.");
            }
        }

        if (options.SnapshotOnStp.Any())
        {
            emulator.SetTraceLine(options.TraceLine);
            var code = RunToSnapshots(emulator, options);
            if (options.TraceLine >= 0 && !string.IsNullOrWhiteSpace(options.TraceFile))
            {
                var trace = emulator.GetTrace();
                if (trace == "")
                    Console.WriteLine($"No trace of line {options.TraceLine}: it needs an EmulatorCore built with /p:VeraTrace=true.");
                else
                    File.WriteAllText(options.TraceFile, trace);
            }
            return code;
        }

        Thread? syncThread = null;
        if (options.SdCardSyncFrom)
        {
            syncThread = emulator.SdCard!.StartX16Watcher();
            syncThread.Start();
        }

        var window = new EmulatorWindow();

        EmulatorWork.Emulator = emulator;
        EmulatorWork.Window = window;

        EmulatorThread = new Thread(EmulatorWork.DoWork);

        window.ControlKeyPressed += EmulatorWindow_ControlKeyPressed;

        EmulatorThread.Priority = System.Threading.ThreadPriority.Highest;
        EmulatorThread.Start();

        window.Run(emulator);

        EmulatorThread.Join();

        if (syncThread != null)
        {
            emulator.SdCard!.StopX16Watcher();
            syncThread.Join();
        }

        window.Dispose();
        Console.WriteLine($"Emulator finished with return '{EmulatorWork.Return}'.");

        // once emulation is over write sdcard if requested
        if (!string.IsNullOrWhiteSpace(options.SdCardWrite))
            emulator.SdCard!.Save(options.SdCardWrite, options.SdCardOverrwrite);

        SaveVeraFlash(emulator, options);

        return 0;
    }

    // Runs the fetch-rom script that ships next to the exe, so it works the same from the
    // release zip/tar and from a dotnet tool install where the script isn't on the PATH.
    private static int FetchRom()
    {
        var windows = OperatingSystem.IsWindows();
        var script = Path.Combine(AppContext.BaseDirectory, windows ? "fetch-rom.bat" : "fetch-rom.sh");

        if (!File.Exists(script))
        {
            Console.WriteLine($"ROM fetch script '{script}' not found.");
            return 2;
        }

        ProcessStartInfo startInfo;
        if (windows)
        {
            // cmd /c strips the outer quotes, so the whole command is wrapped in an extra pair.
            startInfo = new ProcessStartInfo("cmd.exe", $"/c \"\"{script}\" \"{UserRomFolder}\"\"");
        }
        else
        {
            // run through bash, as nuget packages don't keep the executable bit.
            startInfo = new ProcessStartInfo("bash");
            startInfo.ArgumentList.Add(script);
            startInfo.ArgumentList.Add(UserRomFolder);
        }

        startInfo.UseShellExecute = false;

        using var process = Process.Start(startInfo);
        if (process == null)
        {
            Console.WriteLine($"Could not start '{script}'.");
            return 2;
        }

        process.WaitForExit();
        return process.ExitCode;
    }

    private static void EmulatorWindow_ControlKeyPressed(object? sender, ControlKeyPressedEventArgs e)
    {
        if (e.Key != Silk.NET.Input.Key.S)
            return;

        RestartOnStop = true;

        Emulator.Stepping = true;
        Emulator.Control = Control.Run;

        ContinueEvent.WaitOne(); // wait for main thread to stop

        Emulator.Stepping = false;

        var toSave = Emulator.Serialize();

        var filename = Path.Combine(
                string.IsNullOrWhiteSpace(Options.DumpFolder) ?
                    System.IO.Directory.GetCurrentDirectory() :
                    Options.DumpFolder,
                $"BitMagic.Dump.{DateTime.Now:yyyymmdd-HHmmss}.json.zip");

        SdCardImageHelper.WriteFile(filename, new MemoryStream(Encoding.UTF8.GetBytes(toSave)));

        Console.WriteLine($"Dump saved to {filename}");

        ContinueEvent.Set(); // tell main thread to continue
    }

    // runs without a window until each STP, saving a snapshot at each. Returns the process exit code.
    private static int RunToSnapshots(Emulator emulator, CommandLineOptions options)
    {
        var files = options.SnapshotOnStp.ToList();
        var timedOut = false;

        emulator.FrameControl = FrameControl.Run;
        emulator.Control = Control.Run;

        using var timeout = new Timer(_ =>
        {
            timedOut = true;
            emulator.Control = Control.Stop;
        }, null, TimeSpan.FromSeconds(options.Timeout), Timeout.InfiniteTimeSpan);

        for (var i = 0; i < files.Count;)
        {
            var result = emulator.Emulate();

            if (timedOut)
            {
                Console.WriteLine($"Timed out after {options.Timeout} seconds with {files.Count - i} STP{(files.Count - i == 1 ? "" : "s")} still to come.");
                return 3;
            }

            if (result != Emulator.EmulatorResult.DebugOpCode)
            {
                Console.WriteLine($"Stopped with {result} at ${emulator.Pc:X4} before the STP for {files[i]}.");
                return 3;
            }

            var saved = emulator.SaveState();
            var screen = options.SnapshotScreenDrawn ? ScreenImage.Render(emulator) : ScreenImage.RenderFromState(emulator);
            var info = new SnapshotFileInfo
            {
                Name = $"STP {i + 1} at ${emulator.Pc:X4}",
                Created = DateTime.Now,
                BeamX = emulator.Vera.Beam_X,
                BeamY = emulator.Vera.Beam_Y,
                RomSha256 = emulator.RomHash()
            };

            var fullPath = Path.GetFullPath(files[i]);
            var folder = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(folder))
                Directory.CreateDirectory(folder);

            using (var stream = File.Create(fullPath))
                SavedStateFile.Write(stream, saved, info, [("screen.png", ImageFile.ToPng(screen))], options.SnapshotHistory);

            Console.WriteLine($"STP at ${emulator.Pc:X4}, frame {emulator.Vera.Frame_Count}: saved {fullPath}");
            i++;
        }

        SaveVeraFlash(emulator, options);

        return 0;
    }

    private static void SaveVeraFlash(Emulator emulator, CommandLineOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.VeraFlashWrite))
            return;

        emulator.SaveVeraFlash(options.VeraFlashWrite);
        Console.WriteLine($"Wrote VERA's flash to {Path.GetFullPath(options.VeraFlashWrite)}.");
    }

    public static class EmulatorWork
    {
        public static Emulator.EmulatorResult Return { get; set; }
        public static Emulator? Emulator { get; set; } = null;
        public static EmulatorWindow? Window { get; set; } = null;

        public static void DoWork()
        {
            if (Emulator == null)
                throw new ArgumentNullException(nameof(Emulator), "Emulator is null");

            var done = false;

            while (!done)
            {
                do
                {
                    Return = Emulator.Emulate();

                    if (RestartOnStop)
                    {
                        ContinueEvent.Set();        // lets the event know we've stopped
                        ContinueEvent.WaitOne();
                    }

                } while (RestartOnStop);


                if (Return != Emulator.EmulatorResult.ExitCondition)
                {
                    Console.WriteLine($"Result: {Return}");
                    var history = Emulator.History;
                    var idx = (int)Emulator.HistoryPosition - 1;
                    if (idx == -1)
                        idx = 1023;

                    var steps = Emulator.Stepping ? 1 : 1000;

                    if (!Emulator.Stepping)
                        Console.WriteLine($"Last {steps} steps:");

                    var cpu = CpuFactory.GetCpu(Emulator.Cpu.Name);
                    var toOutput = new List<string>();
                    for (var i = 0; i < steps; i++)
                    {
                        var entry = history[idx];
                        var instruction = cpu.GetInstruction([entry.OpCode, (byte)entry.Params, (byte)(entry.Params >> 8), entry.ParamsHigh]);
                        var opCode = (instruction == null ? "???" : $"{instruction.Code.ToLower()} {instruction.Mode.Text(entry.Parameters, entry.PC, instruction.OpCode.Count, cpu.SettingsFromFlags(entry.Flags))}").PadRight(15);

                        toOutput.Add($"Ram:${entry.RamBank:X2} Rom:${entry.RomBank:X2} ${entry.PC:X4} " +
                            $"A:{Register("A", entry.A, entry.AHigh)} X:{Register("X", entry.X, entry.XHigh)} Y:{Register("Y", entry.Y, entry.YHigh)} SP:{Register("SP", entry.SP, entry.SPHigh)} " +
                            $"{Emulator.Cpu.FlagsText(entry.Flags)} - ${entry.OpCode:X2}: {opCode}");
                        if (idx <= 0)
                            idx = 1024;
                        idx--;
                    }

                    string Register(string name, byte low, byte high) =>
                        Emulator.Cpu.Registers.First(i => i.Name == name).Bits == 16 ? $"${high:X2}{low:X2}" : $"${low:X2}";

                    toOutput.Reverse();
                    foreach (var l in toOutput)
                    {
                        Console.WriteLine(l);
                    }
                }

                //Console.WriteLine($"Ram: ${Emulator.Memory[0x00]:X2} Rom: ${Emulator.Memory[0x01]:X2}");
                //for (var i = 0; i < 512; i += 16)
                //{
                //    Console.ForegroundColor = ConsoleColor.White;
                //    Console.Write($"{i:X4}: ");
                //    for (var j = 0; j < 16; j++)
                //    {
                //        if (Emulator.Memory[i + j] != 0)
                //            Console.ForegroundColor = ConsoleColor.White;
                //        else
                //            Console.ForegroundColor = ConsoleColor.DarkGray;
                //        Console.Write($"{Emulator.Memory[i + j]:X2} ");
                //        if (j == 7)
                //            Console.Write(" ");
                //    }
                //    Console.WriteLine();
                //}

                //DisplayMemory(0x800-1, 0xd00 - 0x800);
                //DisplayMemory(0x9f30, 16);

                if (Return == Emulator.EmulatorResult.DebugOpCode || Return == Emulator.EmulatorResult.Stepping)
                {
                    Console.WriteLine("(C)ontinue, (S)tep?");
                    var inp = Console.ReadKey(true);
                    switch (inp.Key)
                    {
                        case ConsoleKey.C:
                            done = false;
                            Emulator.Stepping = false;
                            break;
                        case ConsoleKey.S:
                            done = false;
                            Emulator.Stepping = true;
                            break;
                        default:
                            done = true;
                            break;
                    }
                }
                else
                    done = true;

            }


            if (Emulator.Control != Control.Stop && Return != Emulator.EmulatorResult.Stepping)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("*** Close emulator window to exit ***");
                Window?.PauseAudio();
            }
            Console.ResetColor();
        }

        public static void DisplayMemory(int start, int length)
        {
            if (Emulator == null)
                return;

            Console.WriteLine();
            for (var i = start; i < start + length; i += 16)
            {
                Console.ForegroundColor = ConsoleColor.White;
                Console.Write($"{i:X4}: ");
                for (var j = 0; j < 16; j++)
                {
                    var val = i + j >= 0xa000 ? Emulator.RamBank[i + j - 0xa000] : Emulator.Memory[i + j];
                    if (val != 0)
                        Console.ForegroundColor = ConsoleColor.White;
                    else
                        Console.ForegroundColor = ConsoleColor.DarkGray;
                    Console.Write($"{val:X2} ");
                    if (j == 7)
                        Console.Write(" ");
                }
                Console.WriteLine();
            }
        }
    }
}
