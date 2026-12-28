using BitMagic.Common;
using BitMagic.Compiler.Files;
using BitMagic.TemplateEngine.Compiler;
using BitMagic.TemplateEngine.X16;

namespace BitMagic.X16Emulator.TestHelper;

/// <summary>
/// Runs the template engine without running what it makes, to check the generated code or that a build fails. To run it
/// as well, use <see cref="X16Test.Template"/> or <see cref="X16Test.TemplateFiles"/>.
/// </summary>
public static class X16TestTemplate
{
    private static readonly SemaphoreSlim _templateLock = new(1, 1);

    /// <summary>
    /// Runs the template engine, one at a time: it can't build two at once, as they share the bin folder and the names of
    /// the libraries it loads, and a new MSTest project runs its tests in parallel.
    /// </summary>
    internal static async Task<MacroAssembler.ProcessResult> Build(SourceFileBase source, string filename, TemplateOptions options, IEmulatorLogger logger)
    {
        await _templateLock.WaitAsync();
        try
        {
            return await CsasmEngine.CreateEngine().ProcessFile(source, filename, options, logger);
        }
        finally
        {
            _templateLock.Release();
        }
    }

    /// <summary>
    /// Writes the files to a new folder and runs the template engine on the main one, so it
    /// can import the others.
    /// </summary>
    public static async Task<MacroAssembler.ProcessResult> Build(IReadOnlyDictionary<string, string> files, string main = "main.bmasm", IEmulatorLogger? logger = null)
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

        return await Build(source, source.Path, options, logger ?? new NullLogger());
    }
}
