using BitMagic.Compiler;
using BitMagic.Compiler.Files;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

// a segment whose code is all in .proc blocks: its default procedure has no data of its own, only the procedures
// inside it do, which the compiler used to miss
[TestClass]
public class ProcedureOnly
{
    private static async Task<CompileResult> Compile(string code)
    {
        var project = new Project { Code = new StaticTextFile($".machine CommanderX16R40\n{code}", "unittest.bmasm") };
        return await new BitMagic.Compiler.Compiler(project, new(), new NullLogger()).Compile();
    }

    [TestMethod]
    public async Task AllCodeInAProc_StillWritesTheProgram()
    {
        var result = await Compile("""
            .org $810
            .proc main
                lda #1
                rts
            .endproc
            """);

        var main = result.Data.Values.Single(i => i.IsMain);
        // the main segment starts at $801, so .org $810 pads up to the code, as it would for code outside a .proc
        byte[] expected = [0x01, 0x08, .. new byte[0x0f], 0xa9, 0x01, 0x60];
        CollectionAssert.AreEqual(expected, main.ToArray(), Convert.ToHexString(main.ToArray()));
    }

    [TestMethod]
    public async Task AllCodeInNestedProcs_StillWritesTheProgram()
    {
        var result = await Compile("""
            .org $810
            .proc outer
                .proc inner
                    rts
                .endproc
            .endproc
            """);

        byte[] expected = [0x01, 0x08, .. new byte[0x0f], 0x60];
        CollectionAssert.AreEqual(expected, result.Data.Values.Single(i => i.IsMain).ToArray());
    }

    [TestMethod]
    public async Task SegmentAddress_CantMoveOnceAProcHasCode()
    {
        try
        {
            await Compile("""
                .segment data
                .proc first
                    lda #1
                .endproc
                .segment data $a000
                """);
        }
        catch (Exception e)
        {
            StringAssert.Contains(e.Message, "already has data");
            return;
        }

        Assert.Fail("Moving a segment that already has code in a .proc should fail, or the code ends up at the wrong address.");
    }
}
