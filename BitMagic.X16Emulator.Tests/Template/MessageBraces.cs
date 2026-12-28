using BitMagic.Compiler.Files;
using BitMagic.TemplateEngine.Compiler;
using BitMagic.TemplateEngine.X16;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Templating;

// The { } in a .log or .exception are for the debugger, so the template leaves them. @( ) is still C#, and so are
// braces in any other line.
[TestClass]
public class MessageBraces
{
    [TestMethod]
    public async Task Kept_In_Messages()
    {
        var folder = Path.Combine(Path.GetTempPath(), "BitMagic.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var path = Path.Combine(folder, "main.bmasm");
            File.WriteAllText(path, /*lang=bmasm*/ """
                .machine CommanderX16R40
                .org $810
                var max = 5;
                    .log "X is {CPU.X} of @(max)"
                    .LOG {CPU.X}
                    .exception "{@(max + 1)}, @(new[] { max, 2 }.Length)"
                    lda #{max}
                """);

            var source = new BitMagicProjectFile(path);
            await source.Load();
            var result = await CsasmEngine.CreateEngine().ProcessFile(source, path, new TemplateOptions { BinFolder = Path.Combine(folder, "bin") }, new NullLogger());

            CollectionAssert.AreEqual(new[] { ".log \"X is {CPU.X} of 5\"", ".LOG {CPU.X}", ".exception \"{6}, 2\"", "lda #5" },
                result.Content.Select(i => i.Trim()).Where(i => i.Length != 0).Skip(2).ToArray(), string.Join("\n", result.Content));
        }
        finally
        {
            try { Directory.Delete(folder, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
    }
}
