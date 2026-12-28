using BitMagic.Compiler;
using BitMagic.Compiler.Exceptions;
using BitMagic.Compiler.Files;
using BitMagic.Compiler.Warnings;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

// The sizes of the 65816's registers a .proc is called with and returns with, and the warnings where they're wrong
[TestClass]
public class Assemble65816RegisterSizes
{
    private static async Task<CompileResult> Build(string code, string cpu = "WDC65c816")
    {
        var project = new Project { Code = new StaticTextFile($".machine CommanderX16\n.cpu {cpu}\n.org $810\n{code}", "unittest.bmasm") };
        return await new BitMagic.Compiler.Compiler(project, new(), new NullLogger()).Compile();
    }

    private static async Task<string[]> Warnings(string code) => (await Build(code)).State.Warnings.Select(i => i.ToString()).ToArray();

    private static async Task NoWarnings(string code) => Assert.AreEqual("", string.Join("\n", await Warnings(code)));

    private static async Task Warns(string code, params string[] expected)
    {
        var warnings = await Warnings(code);
        Assert.AreEqual(expected.Length, warnings.Length, string.Join("\n", warnings));
        for (var i = 0; i < expected.Length; i++)
            StringAssert.Contains(warnings[i], expected[i]);
    }

    private static async Task<string> Bytes(string code) => string.Join(" | ",
        Lines((await Build(code)).State.Segments.Values.SelectMany(i => i.DefaultProcedure.Values))
        .OrderBy(i => i.Address).Select(i => string.Join(' ', i.Data.Select(b => $"{b:X2}"))));

    private static IEnumerable<Line> Lines(IEnumerable<Procedure> procedures) =>
        procedures.SelectMany(i => i.Data.OfType<Line>().Concat(Lines(i.Procedures)));

    [TestMethod]
    [DataRow("", "A9 01 | A2 01 | 60")]
    [DataRow("a8 i8", "A9 01 | A2 01 | 60")]
    [DataRow("a16", "A9 01 00 | A2 01 | 60")]
    [DataRow("i16", "A9 01 | A2 01 00 | 60")]
    [DataRow("a16 i16", "A9 01 00 | A2 01 00 | 60")]
    [DataRow("i16, a16 ; both", "A9 01 00 | A2 01 00 | 60")]
    public async Task Proc_StartsWithItsSizes(string sizes, string expected) =>
        Assert.AreEqual(expected, await Bytes($".proc test {sizes}\nlda #1\nldx #1\nrts\n.endproc"));

    [TestMethod]
    public async Task Proc_ReopenedKeepsItsSizes() =>
        Assert.AreEqual("A9 01 00 | A9 01 00", await Bytes(".proc test a16\nlda #1\n.endproc\n.proc test\nlda #1\n.endproc"));

    [TestMethod]
    [DataRow(".proc test a16\nrts\n.endproc\n.proc test a8\nrts\n.endproc", "other settings")]
    [DataRow(".proc test a16 a8\nrts\n.endproc", "already has what 'a8' says")]
    [DataRow(".proc test wide\nrts\n.endproc", "'wide' isn't something")]
    [DataRow(".proc test returns\nrts\n.endproc", "'returns' needs what's different")]
    [DataRow(".proc test returns any\nrts\n.endproc", "'any' goes before")]
    [DataRow(".proc a16\nrts\n.endproc", "needs a name before 'a16'")]
    public async Task Proc_SizesThatAreWrong_SaySo(string code, string expected) =>
        StringAssert.Contains((await Assert.ThrowsAsync<CompilerException>(() => Build(code))).Message, expected);

    [TestMethod]
    public async Task Proc_SizesArentForThe65C02()
    {
        StringAssert.Contains((await Assert.ThrowsAsync<CompilerException>(() => Build(".proc test a16\nrts\n.endproc", "WDC65c02"))).Message, "'a16' is for the WDC65c816, but this is being built for the WDC65c02");
        StringAssert.Contains((await Assert.ThrowsAsync<CompilerException>(() => Build(".proc test wide\nrts\n.endproc", "WDC65c02"))).Message, "one too many");

        // and it can still have a .proc called one
        await Build("jsr a16\nstp\n.proc a16\nrts\n.endproc", "WDC65c02");
    }

    private const string Add = "\n.proc add a16\nadc #$1234\nrts\n.endproc";
    private const string Get = "\n.proc get returns a16\nrep #$20\nlda $12\nrts\n.endproc";
    private const string Both = "\n.proc both any\nphp\nrep #$30\nlda #$1234\nplp\nrts\n.endproc";
    private const string Plain = "\n.proc plain\nlda #$12\nrts\n.endproc";

    [TestMethod]
    [DataRow("rep #$20\njsr add\nstp" + Add)]
    [DataRow(".a16\njsr add\nlda #$1234\nstp" + Add)]
    [DataRow("jsr plain\nlda #$12\nstp" + Plain)]
    [DataRow("jsr both\nlda #$12\nrep #$30\njsr both\nlda #$1234\nstp" + Both)]
    [DataRow("jsr get\n.a16\nlda #$1234\nstp" + Get)]
    [DataRow("jsr get\nrep #$20\nlda #$1234\nstp" + Get)]
    [DataRow("jsr get\nsep #$30\nlda #$12\nstp" + Get)]
    [DataRow("php\njsr get\nplp\nlda #$12\nstp" + Get)]
    [DataRow("jmp here\n.here:\nrep #$20\nbra here")]
    [DataRow("rep #$20\njsr (table,x)\nstp\n.table:\n.word plain" + Plain)]
    public async Task Calls_ThatAreRight(string code) => await NoWarnings(code);

    [TestMethod]
    [DataRow("jsr add\nstp", "'add' needs A to be 16 bit, but it's 8 bit at 'jsr add'")]
    [DataRow("jsl add\nstp", "'add' needs A to be 16 bit")]
    [DataRow("jmp add", "'add' needs A to be 16 bit")]
    [DataRow("bne add\nstp", "'add' needs A to be 16 bit")]
    [DataRow("brl add", "'add' needs A to be 16 bit")]
    [DataRow("jsr App:Main:add\nstp", "needs A to be 16 bit")]
    [DataRow(".export other add\njsr other\nstp", "'other' needs A to be 16 bit")]
    [DataRow("rep #$30\njsr add\nstp", "'add' needs X/Y to be 8 bit, but it's 16 bit")]
    public async Task Calls_WithTheWrongSizes(string code, string expected)
    {
        // a stp has no sizes, so the code after a call that's wrong is right for what it returns with
        var warnings = await Warnings(code + Add);
        StringAssert.Contains(warnings[0], expected);
    }

    [TestMethod]
    public async Task Calls_BeforeAndAfterTheProc()
    {
        await Warns(Add.Trim() + "\njsr add\n.a16\nstp", "needs A to be 16 bit");
        await Warns("jsr add\n.a16\nstp" + Add, "needs A to be 16 bit, but it's 8 bit at 'jsr add'. On line 4 ");
    }

    [TestMethod]
    public async Task AnUndeclaredProc_Is8Bit() =>
        await Warns("rep #$30\njsr plain\nsep #$30\nstp" + Plain, "'plain' needs A to be 8 bit", "'plain' needs X/Y to be 8 bit");

    [TestMethod]
    public async Task TheCodeAfterACall() =>
        await Warns("jsr get\nlda #$12\nstp" + Get, "'jsr get' returns with A at 16 bit, but the code after it is compiled for 8 bit. Put '.a16' after it. On line 4 ");

    [TestMethod]
    public async Task Returns()
    {
        await Warns(".proc test\nrep #$20\nrts\n.endproc", "'test' should return with A at 8 bit, but it's 16 bit at this 'rts'. If that's right, put 'returns a16'");
        await Warns(".proc test a16 returns a8\nrtl\n.endproc", "should return with A at 8 bit, but it's 16 bit at this 'rtl'");
        await NoWarnings(".proc test a16 returns a8 i16\nsep #$20\nrep #$10\nrts\n.endproc");
        await NoWarnings(".proc test any\nrep #$30\nrts\n.endproc");
        await NoWarnings("rep #$30\nrts"); // not a .proc
    }

    // php and plp are followed, including where there's more than one way out
    [TestMethod]
    public async Task PhpAndPlp()
    {
        Assert.AreEqual("08 | C2 20 | A9 01 00 | 28 | A9 01", await Bytes("php\nrep #$20\nlda #1\nplp\nlda #1"));
        await NoWarnings(".proc test\nphp\nrep #$20\nbne other\nplp\nrts\n.other:\nplp\nlda #$12\nrts\n.endproc");
        await Warns("rep #$20\nplp\nlda #$1234", "'lda #$1234' is 1 or 2 bytes depending on whether A is 8 bit or 16 bit, which isn't known here. It's compiled for 16 bit.");
        await NoWarnings("plp\nlda.b #$12\n.a8\nlda #$12");
    }

    [TestMethod]
    public async Task Xce()
    {
        await NoWarnings("clc\nxce\nlda #$12\nrep #$30\nldx #$1234\nsec\nxce\n.a8\n.i8\nlda #$12");
        await Warns("clc\nxce\nrep #$30\nsec\nxce\nldx #$1234", "depending on whether X/Y is");
    }

    [TestMethod]
    public async Task Any_NeedsASizeForAnImmediate()
    {
        await Warns(".proc test any\nlda #1\nrts\n.endproc", "'lda #1' is 1 or 2 bytes depending on whether A is");
        await NoWarnings(".proc test a16 any\nlda #1\nrts\n.endproc");
        await Warns(".proc test a16 any\nldx #1\nrts\n.endproc", "depending on whether X/Y is");
    }

    // the kernal is called with 8 bit registers, other than extapi16
    [TestMethod]
    public async Task TheKernal()
    {
        await NoWarnings("jsr $ffd2\njmp $ffd2");
        await NoWarnings(".const CHROUT = $ffd2\nrep #$30\nsep #$30\njsr CHROUT\nstp");
        await Warns(".const CHROUT = $ffd2\nrep #$20\njsr CHROUT\n.a8\nstp", "'CHROUT' needs A to be 8 bit, but it's 16 bit");
        await Warns("rep #$10\njsr $ffd2\n.i8\nstp", "'$ffd2' needs X/Y to be 8 bit");

        await NoWarnings("rep #$30\nlda #1\njsr $fea8\nlda #$1234\nstp");
        await NoWarnings("rep #$20\nlda #7\njsr $fea8\n.a8\n.i8\nstp");
        await Warns("jsr $fea8\nstp", "'$fea8' needs A to be 16 bit");

        // somewhere else in the ROM isn't known
        await NoWarnings("rep #$30\njsr $c000\nstp");
    }

    // a second 64K is the first again, on the X16
    [TestMethod]
    public async Task TheBankOfAnAddress()
    {
        await Warns("lda $123456", "The CommanderX16 ignores the bank in 'lda $123456': $123456 is the same as $3456.");
        await Warns("jsl $010810\nstp", "$010810 is the same as $0810");
        await Warns("mvn 1, 2", "ignores the banks in 'mvn 1, 2'");
        await NoWarnings("lda.l $1234\njsl next\n.next:\nmvn 0,0");
    }

    // as the X16's documentation writes them
    [TestMethod]
    [DataRow("mvn #$20,#$34", "54 34 20")]
    [DataRow("mvp $20,$34", "44 34 20")]
    [DataRow("jmp [$2034]", "DC 34 20")]
    [DataRow("brk", "00")]
    [DataRow("brk #$20", "00 20")]
    public async Task OtherWaysToWriteThem(string code, string expected) => Assert.AreEqual(expected, await Bytes(code));

    // none of it is for the 65C02
    [TestMethod]
    public async Task The65C02HasNoSizes()
    {
        var result = await Build("jsr test\nplp\nlda #$12\njsr $ffd2\nstp\n.proc test\nphp\nrts\n.endproc", "WDC65c02");
        Assert.AreEqual(0, result.State.Warnings.Count);
    }
}
