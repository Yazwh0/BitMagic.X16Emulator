using BitMagic.Common;
using BitMagic.Compiler.Files;
using BitMagic.TemplateEngine.Compiler;
using BitMagic.TemplateEngine.X16;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Templating;

// Windows paths don't care about case, so the same file can arrive as "c:\..." (VS Code) one time and "C:\..." the
// next. The cache reuses the compiled template either way, and its line map has to match the file it came from.
[TestClass]
public class PathCasing
{
    private static async Task<MacroAssembler.ProcessResult> Build(string path, string binFolder)
    {
        var source = new BitMagicProjectFile(path);
        await source.Load();
        var result = await CsasmEngine.CreateEngine().ProcessFile(source, path, new TemplateOptions { BinFolder = binFolder }, new NullLogger());
        result.SetName("main.generated.bmasm");
        result.SetParentAndMap(source);
        return result;
    }

    [TestMethod]
    public async Task CachedTemplate_FromTheSameFileWithItsDriveInTheOtherCase()
    {
        if (!OperatingSystem.IsWindows())
            Assert.Inconclusive("Only Windows paths ignore case.");

        var folder = Path.Combine(Path.GetTempPath(), "BitMagic.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var path = Path.Combine(folder, "main.bmasm");
            File.WriteAllText(path, ".machine CommanderX16R40\n.org $810\n@(\"lda #1\")\n    stp\n");
            var bin = Path.Combine(folder, "bin");
            var lower = char.ToLowerInvariant(path[0]) + path[1..];
            var upper = char.ToUpperInvariant(path[0]) + path[1..];

            await Build(lower, bin);
            // the second build reuses the first's compiled template; it used to fail with "cannot find file ... in build state"
            var result = await Build(upper, bin);

            Assert.IsTrue(result.Content.Any(i => i.Contains("lda #1")), string.Join("\n", result.Content));
        }
        finally
        {
            try { Directory.Delete(folder, true); } catch (IOException) { }
        }
    }
}
