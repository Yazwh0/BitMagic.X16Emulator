using BitMagic.Common;
using BitMagic.Compiler.Files;
using BitMagic.Machines;
using BitMagic.TemplateEngine.Compiler;
using BitMagic.TemplateEngine.X16;

namespace BitMagic.X16Emulator.TestHelper;

/// <summary>
/// Runs the template engine without running what it makes, to check the generated code or that a build fails. To run it
/// as well, use <see cref="X16Test.Template"/> or <see cref="X16Test.TemplateFiles"/>.
/// </summary>
public static class X16TestTemplate
{
    // cpu is for source that doesn't say, null for the usual one
    internal static Task<MacroAssembler.ProcessResult> Build(SourceFileBase source, string filename, TemplateOptions options, IEmulatorLogger logger, ICpu? cpu = null) =>
        CsasmEngine.CreateEngine(Target.Find(source.Content, cpu).Cpu).ProcessFile(source, filename, options, logger);

    /// <summary>
    /// Writes the files to a new folder and runs the template engine on the main one, so it
    /// can import the others.
    /// </summary>
    public static Task<MacroAssembler.ProcessResult> Build(IReadOnlyDictionary<string, string> files, string main = "main.bmasm", IEmulatorLogger? logger = null) =>
        Build(files, main, logger, null);

    internal static async Task<MacroAssembler.ProcessResult> Build(IReadOnlyDictionary<string, string> files, string main, IEmulatorLogger? logger, ICpu? cpu)
    {
        var folder = Path.Combine(Path.GetTempPath(), "BitMagic.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);

        foreach (var (name, content) in files)
        {
            var path = Path.Combine(folder, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!); // names can include a folder
            File.WriteAllText(path, content);
        }

        var source = new BitMagicProjectFile(Path.Combine(folder, main));
        await source.Load();

        var options = new TemplateOptions { BinFolder = Path.Combine(folder, "bin"), Rebuild = true };

        return await Build(source, source.Path, options, logger ?? new NullLogger(), cpu);
    }
}
