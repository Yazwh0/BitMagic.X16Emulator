using BitMagic.Compiler;
using BitMagic.Compiler.Files;
using BitMagic.X16Emulator.TestHelper;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.CompilerTests;

// a named label goes on its own line. Anything after it but a comment used to be dropped without a word.
[TestClass]
public class LabelLines
{
    private static async Task<CompileResult> Compile(string code)
    {
        var project = new Project { Code = new StaticTextFile(".machine CommanderX16R40\n.org $810\n" + code, "unittest.bmasm") };
        var compiler = new BitMagic.Compiler.Compiler(project, new(), new NullLogger());
        return await compiler.Compile();
    }

    private static async Task<string> CompileFails(string code)
    {
        try
        {
            await Compile(code);
        }
        catch (Exception e)
        {
            return e.Message;
        }

        Assert.Fail("Expected the code not to compile.");
        return null!;
    }

    private static byte[] CodeFrom810(CompileResult result) => result.Data["Main"].ToArray()[(2 + 0x810 - 0x801)..];

    [TestMethod]
    public async Task Instruction_Fails()
    {
        var message = await CompileFails(".foo: lda 0\n    stp");

        StringAssert.Contains(message, "A label goes on its own line");
        StringAssert.Contains(message, "'lda 0'");
        StringAssert.Contains(message, "'.foo:'");
    }

    [TestMethod]
    public async Task Data_Fails()
    {
        var message = await CompileFails(".table: .byte 1, 2, 3");

        StringAssert.Contains(message, "'.byte 1, 2, 3'");
    }

    [TestMethod]
    public async Task Indented_Fails()
    {
        var message = await CompileFails("    .loop:   inx\n    bne loop");

        StringAssert.Contains(message, "'inx'");
    }

    [TestMethod]
    public async Task Comment_Allowed()
    {
        var result = await Compile(".foo:   ; the start\n    lda #1\n.bar: ; also a comment\n    stp");

        CollectionAssert.AreEqual(new byte[] { 0xa9, 0x01, 0xdb }, CodeFrom810(result));
    }

    [TestMethod]
    public async Task Alone_Allowed()
    {
        var result = await Compile(".foo:\n    lda #1\n.bar:   \n    stp");

        CollectionAssert.AreEqual(new byte[] { 0xa9, 0x01, 0xdb }, CodeFrom810(result));
    }

    [TestMethod]
    public async Task AnonymousLabel_StillSharesItsLine()
    {
        var result = await Compile(".: nop\n.: bra -");

        CollectionAssert.AreEqual(new byte[] { 0xea, 0x80, 0xfe }, CodeFrom810(result));
    }
}
