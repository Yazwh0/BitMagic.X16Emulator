using BitMagic.Common;
using BitMagic.Compiler.Files;
using BitMagic.Machines;
using BitMagic.TemplateEngine.Compiler;
using BitMagic.TemplateEngine.X16;
using BitMagic.X16Emulator.TestHelper;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Templating;

// An opcode the CPU doesn't have is C# to the template engine, so it has to work out that it wasn't meant to be
[TestClass]
public class OtherCpus
{
    private const string Has816 = "but the WDC65c816 does. Put \"cpu\": \"WDC65c816\" in the project file.";

    private static async Task<List<CompilationError>> Errors(string code, string? cpu = null)
    {
        var folder = Path.Combine(Path.GetTempPath(), "BitMagic.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var path = Path.Combine(folder, "main.bmasm");
            File.WriteAllText(path, code);
            var source = new BitMagicProjectFile(path);
            await source.Load();

            var exception = await Assert.ThrowsExactlyAsync<TemplateCompilationException>(() =>
                CsasmEngine.CreateEngine(Target.Get(null, cpu)).ProcessFile(source, path, new TemplateOptions { BinFolder = Path.Combine(folder, "bin") }, new NullLogger()));
            return exception.Errors;
        }
        finally
        {
            try { Directory.Delete(folder, true); } catch (IOException) { }
        }
    }

    [TestMethod]
    [DataRow("rep #$30")]
    [DataRow("xba")]
    [DataRow("    XCE ; to native mode")]
    [DataRow("jsl draw")]
    [DataRow("jml [$1234]")]
    [DataRow("mvn #0, #1")]
    [DataRow("pei ($12)")]
    [DataRow("pea.w $12")]
    public async Task AnOpcodeOfAnotherCpu(string line)
    {
        var errors = await Errors($"    lda #1\n{line}\n    stp\n");
        Assert.AreEqual(1, errors.Count, string.Join("\n", errors.Select(i => $"{i.LineNumber}: {i.ErrorText}")));
        var error = errors[0];

        Assert.AreEqual(2, error.LineNumber);
        StringAssert.StartsWith(error.ErrorText, "The WDC65c02 doesn't have '");
        StringAssert.EndsWith(error.ErrorText, Has816);
    }

    [TestMethod]
    public async Task ALotOfThem()
    {
        var errors = await Errors("    clc\n    xce\n    rep #$30\n    lda #1\n\n    phb\n    plb\n    stp\n");

        Assert.AreNotEqual(0, errors.Count);
        foreach (var error in errors)
            StringAssert.EndsWith(error.ErrorText, Has816);
        CollectionAssert.AllItemsAreUnique(errors.Select(i => i.LineNumber).ToArray());
    }

    [TestMethod]
    public async Task OnA65816()
    {
        var error = (await Errors("    rmb0 $12\n", "65c816")).Single();
        Assert.AreEqual("The WDC65c816 doesn't have 'rmb0', but the WDC65c02 and CSG65ce02 do. Put \"cpu\": \"WDC65c02\" in the project file.", error.ErrorText);
    }

    // a name in C# can be an opcode somewhere, and its errors are still C#'s
    [TestMethod]
    [DataRow("var per = 1;\nper = \"a\";", 2)]
    [DataRow("var tab = 1;\ntab += missing;", 2)]
    [DataRow("/*\nsee the docs */\nvar i = missing;", 3)]
    [DataRow("int rep(int i) => i;\nrep(\"a\");", 2)]
    public async Task CSharp_StaysCSharp(string code, int line)
    {
        var error = (await Errors(code + "\n    stp\n")).Single();
        Assert.AreEqual(line, error.LineNumber);
        Assert.IsFalse(error.ErrorText.Contains("doesn't have"), error.ErrorText);
    }
}
