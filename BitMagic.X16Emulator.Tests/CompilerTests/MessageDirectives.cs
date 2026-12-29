using BitMagic.Common;
using BitMagic.Compiler;
using BitMagic.Compiler.Files;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

// .log and .exception attach a debug action with a message to the next line, they don't emit anything
[TestClass]
public class MessageDirectives
{
    private static async Task<(byte[] Code, List<IDebugAction> Actions)> Compile(string lines)
    {
        var manager = new DebugActionManager();
        var project = new Project { Code = new StaticTextFile($".machine CommanderX16R40\n.org $810\n{lines}\n    stp", "unittest.bmasm") };
        var result = await new BitMagic.Compiler.Compiler(project, manager, new NullLogger()).Compile();
        var main = result.Data.Values.First(i => i.IsMain);

        var actions = new List<IDebugAction>();
        // each byte of the instruction has it
        foreach (var data in main.DebugData.Where(i => (i & DebugConstants.DebugAction) != 0).Distinct())
        {
            for (var action = manager.GetAction(data >> DebugConstants.DebugActionShift & DebugConstants.DebugActionMask); action != null; action = action.NextAction)
                actions.Add(action);
        }

        return (main.ToArray(), actions);
    }

    private static DebugMessage? Message(IDebugAction action) => action is LogAction log ? log.Message : ((ExceptionAction)action).Message;

    [TestMethod]
    [DataRow("\"hello\"", "hello", false)]
    [DataRow("\"A is {CPU.A}, X is {CPU.X}\" ; a comment", "A is {CPU.A}, X is {CPU.X}", false)]
    [DataRow("\"a; b // c\" // a comment", "a; b // c", false)]
    [DataRow("\"say \\\"hi\\\"\"", "say \\\"hi\\\"", false)]
    [DataRow("message = \"hello\"", "hello", false)]
    [DataRow("CPU.A", "CPU.A", true)]
    [DataRow("CPU.Ram[CPU.X * 2] ; a comment", "CPU.Ram[CPU.X * 2]", true)]
    [DataRow("CPU.A == 1 ? \"one\" : \"other\"", "CPU.A == 1 ? \"one\" : \"other\"", true)]
    [DataRow("\"a\" + \"b\"", "\"a\" + \"b\"", true)]
    public async Task Same_Message_For_Both(string parameter, string text, bool isExpression)
    {
        foreach (var verb in new[] { ".log", ".exception" })
        {
            var (code, actions) = await Compile($"    {verb} {parameter}\n    lda #1");

            CollectionAssert.AreEqual(new byte[] { 0xa9, 0x01, 0xdb }, code[^3..], "Nothing should be emitted for the directive.");

            var action = actions.Single();
            Assert.AreEqual(verb == ".log" ? DebugActionType.Log : DebugActionType.Exception, action.DebugActionType);
            Assert.AreEqual(text, Message(action)!.Text, verb);
            Assert.AreEqual(isExpression, Message(action)!.IsExpression, verb);
        }
    }

    [TestMethod]
    public async Task Exception_Without_A_Message()
    {
        var (_, actions) = await Compile("    .exception ; a comment\n    lda #1");

        Assert.IsNull(((ExceptionAction)actions.Single()).Message);
    }

    [TestMethod]
    [DataRow(".log", "'.log' needs a message")]
    [DataRow(".log ; a comment", "'.log' needs a message")]
    [DataRow(".log \"hello", "'.log' message is missing a quote")]
    [DataRow(".exception hello\"", "'.exception' message is missing a quote")]
    public async Task Bad_Messages(string line, string expected)
    {
        try
        {
            await Compile($"    {line}\n    lda #1");
        }
        catch (Exception e)
        {
            StringAssert.Contains(e.Message, expected);
            return;
        }

        Assert.Fail($"Expected '{line}' not to compile.");
    }

    [TestMethod]
    public async Task Share_A_Line_In_Order()
    {
        var (_, actions) = await Compile("    .log \"one\"\n    .log CPU.A\n    .exception \"three\"\n    lda #1");

        CollectionAssert.AreEqual(new[] { "one", "CPU.A", "three" }, actions.Select(i => Message(i)!.Text).ToArray());
    }

    [TestMethod]
    public async Task Uses_The_Names_Where_It_Is()
    {
        var (_, actions) = await Compile("    .proc one\n    .const size = 1\n    .log size\n    rts\n    .endproc\n    .proc two\n    .const size = 2\n    .log size\n    rts\n    .endproc");

        var sizes = actions.Select(i =>
        {
            Assert.IsTrue(Message(i)!.Variables.TryGetValueIgnoringVisibility("size", new SourceFilePosition(), out var value));
            return value.Value;
        }).ToArray();

        CollectionAssert.AreEqual(new[] { 1, 2 }, sizes);
    }

    [TestMethod]
    public async Task A_Quote_Character_Before_A_Comment()
    {
        var (code, _) = await Compile("    .const quote = '\"' ; a \"comment\"\n    lda #quote");

        CollectionAssert.AreEqual(new byte[] { 0xa9, 0x22, 0xdb }, code[^3..]);
    }
}
