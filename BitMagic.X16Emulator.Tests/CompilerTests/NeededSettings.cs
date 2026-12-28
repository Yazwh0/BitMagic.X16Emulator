using BitMagic.Common;
using BitMagic.Compiler;
using BitMagic.Compiler.Files;
using BitMagic.Cpu;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

// The debug data says which register sizes each instruction is compiled for, so the debugger can stop if they're wrong
[TestClass]
public class NeededSettings
{
    private static readonly IReadOnlyList<CpuSetting> _settings = new WDC65c816().Settings;

    private static async Task<uint[]> DebugData(string code, string cpu = "WDC65c816")
    {
        var project = new Project { Code = new StaticTextFile($".machine CommanderX16\n.cpu {cpu}\n.org $810\n{code}", "unittest.bmasm") };
        return (await new BitMagic.Compiler.Compiler(project, new(), new NullLogger()).Compile()).Data.Values.First(i => i.IsMain).DebugData[(0x810 - 0x801)..];
    }

    private static string Text(uint flags) => string.Join(' ', _settings.Select(i => (i, CodeSettings.GetNeeds(_settings, flags)[i])).Where(i => i.Item2 != null).Select(i => i.i.Values[i.Item2!.Value].Word));

    [TestMethod]
    [DataRow("rep #$20\n", "lda #1", "a16")]
    [DataRow("rep #$20\n", "lda $30", "a16")]
    [DataRow("rep #$20\n", "inc $30, x", "a16")]
    [DataRow("sep #$20\n", "pha", "a8")]
    [DataRow("rep #$10\n", "ldx #1", "i16")]
    [DataRow("rep #$10\n", "iny", "i16")]
    [DataRow("rep #$10\n", "tax", "i16")]
    [DataRow("rep #$30\n", "txa", "a16")]
    [DataRow("rep #$30\n", "nop", "")]
    [DataRow("rep #$30\n", "php", "")]
    [DataRow("rep #$30\n", "jsr $900", "")]
    [DataRow("rep #$30\n", "sep #$20", "")]
    public async Task EachInstruction(string before, string code, string expected) =>
        Assert.AreEqual(expected, Text((await DebugData(before + code))[2]));

    [TestMethod]
    public async Task AnyIsntKnown_ButAnImmediateIsWhatItsBuiltFor()
    {
        // in a .proc for any sizes, so nothing's known but what it's assembled as
        var data = await DebugData(".proc test any\nsta $30\nlda #1\nrts\n.endproc");
        Assert.AreEqual("", Text(data[0]));
        Assert.AreEqual("a8", Text(data[2]));
    }

    [TestMethod]
    public async Task OnlyTheOpcode()
    {
        var data = await DebugData("rep #$20\nlda #1");
        CollectionAssert.AreEqual(new uint[] { 0, 0 }, data[3..5]);
    }

    [TestMethod]
    public async Task NothingForACpuWithoutSettings() =>
        Assert.IsTrue((await DebugData("lda #1\nsta $30\nldx #2", "WDC65c02")).All(i => i == 0));

    // they're in the same number
    [TestMethod]
    public async Task WithADebugAction()
    {
        var data = await DebugData("rep #$20\n.log \"here\"\nlda #1");
        Assert.AreEqual("a16", Text(data[2]));
        Assert.AreEqual(1u, data[2] >> DebugConstants.DebugActionShift & DebugConstants.DebugActionMask);
        Assert.AreNotEqual(0u, data[2] & DebugConstants.DebugAction);
    }
}
