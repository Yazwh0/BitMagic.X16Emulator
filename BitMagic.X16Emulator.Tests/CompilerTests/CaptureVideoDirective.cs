using BitMagic.Common;
using BitMagic.Compiler;
using BitMagic.Compiler.Files;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

// .capturevideo attaches a debug action to the next line, it doesn't emit anything
[TestClass]
public class CaptureVideoDirective
{
    private static async Task<(byte[] Code, uint[] DebugData)> Compile(string lines, DebugActionManager? manager = null)
    {
        var project = new Project { Code = new StaticTextFile($".machine CommanderX16R40\n.org $810\n{lines}\n    stp", "unittest.bmasm") };
        var result = await new BitMagic.Compiler.Compiler(project, manager ?? new(), new NullLogger()).Compile();
        var main = result.Data.Values.First(i => i.IsMain);
        return (main.ToArray(), main.DebugData);
    }

    private static List<IDebugAction> Actions(DebugActionManager manager, uint debugData)
    {
        Assert.AreEqual(DebugConstants.DebugAction, debugData & DebugConstants.DebugAction, "The line should have a debug action.");

        var actions = new List<IDebugAction>();
        var action = manager.GetAction(debugData >> DebugConstants.DebugActionShift & DebugConstants.DebugActionMask);
        Assert.IsNotNull(action, $"Action {debugData >> DebugConstants.DebugActionShift} should exist.");

        while (action != null)
        {
            actions.Add(action);
            action = action.NextAction;
        }

        return actions;
    }

    private static async Task<string> Fails(string line)
    {
        try
        {
            await Compile(line);
        }
        catch (Exception e)
        {
            return e.Message;
        }

        Assert.Fail($"Expected '{line}' not to compile.");
        return "";
    }

    [TestMethod]
    public async Task Start_With_A_Filename()
    {
        var manager = new DebugActionManager();
        var (code, debugData) = await Compile("    .capturevideo start \"intro.mp4\"\n    lda #1", manager);

        CollectionAssert.AreEqual(new byte[] { 0xa9, 0x01, 0xdb }, code[^3..], "Nothing should be emitted for the directive.");

        var action = (CaptureVideoAction)Actions(manager, debugData[^3]).Single();
        Assert.AreEqual(CaptureVideoCommand.Start, action.Command);
        Assert.AreEqual("intro.mp4", action.Filename);
    }

    [TestMethod]
    public async Task Stop_And_Call()
    {
        var manager = new DebugActionManager();
        var (_, debugData) = await Compile("    .capturevideo call\n    lda #1\n    .capturevideo STOP\n    lda #2", manager);

        var call = (CaptureVideoAction)Actions(manager, debugData[^5]).Single();
        Assert.AreEqual(CaptureVideoCommand.Call, call.Command);
        Assert.IsNull(call.Filename);

        var stop = (CaptureVideoAction)Actions(manager, debugData[^3]).Single();
        Assert.AreEqual(CaptureVideoCommand.Stop, stop.Command);
    }

    [TestMethod]
    public async Task Shares_A_Line_With_Debugload()
    {
        var manager = new DebugActionManager();
        var (_, debugData) = await Compile("    .debugload \"other.prg\" $a000\n    .capturevideo start\n    lda #1", manager);

        var actions = Actions(manager, debugData[^3]);
        Assert.AreEqual(2, actions.Count);
        Assert.IsInstanceOfType(actions[0], typeof(DebugLoadAction));
        Assert.IsInstanceOfType(actions[1], typeof(CaptureVideoAction));
    }

    // the manager is shared by every compile in a debug session, so a second file's actions must still be found
    [TestMethod]
    public async Task Ids_Match_Across_Compiles()
    {
        var manager = new DebugActionManager();
        await Compile("    .capturevideo start \"first.mp4\"\n    lda #1", manager);
        var (_, debugData) = await Compile("    .capturevideo start \"second.mp4\"\n    lda #1", manager);

        var action = (CaptureVideoAction)Actions(manager, debugData[^3]).Single();
        Assert.AreEqual("second.mp4", action.Filename);
    }

    [TestMethod]
    public async Task Bad_Parameters()
    {
        StringAssert.Contains(await Fails("    .capturevideo"), "start, stop or call");
        StringAssert.Contains(await Fails("    .capturevideo record"), "not 'record'");
        StringAssert.Contains(await Fails("    .capturevideo 1"), "not '1'");
        StringAssert.Contains(await Fails("    .capturevideo stop \"x.mp4\""), "doesn't take a filename");
    }
}
