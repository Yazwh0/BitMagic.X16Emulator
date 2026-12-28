using BitMagic.Compiler;
using BitMagic.Compiler.Exceptions;
using BitMagic.Compiler.Files;
using BitMagic.Machines;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

// The machine and CPU the code is for: told by the project, or from the source if there isn't one
[TestClass]
public class Targets
{
    private static async Task<CompileResult> Build(string code, Target? target = null, CompileOptions? options = null)
    {
        var project = new Project { Code = new StaticTextFile(code, "unittest.bmasm"), Target = target, CompileOptions = options ?? new() };
        return await new BitMagic.Compiler.Compiler(project, new(), new NullLogger()).Compile();
    }

    private static async Task Fails(string code, Target? target, params string[] expected)
    {
        var message = (await Assert.ThrowsAsync<CompilerException>(() => Build(code, target))).Message;
        foreach (var i in expected)
            StringAssert.Contains(message, i);
    }

    [TestMethod]
    [DataRow(null, null, "CommanderX16", "WDC65c02")]
    [DataRow("CommanderX16R42", "", "CommanderX16", "WDC65c02")]
    [DataRow("CommanderX16", "65c816", "CommanderX16", "WDC65c816")]
    [DataRow("NoMachine", null, "NoMachine", "WDC65c02")]
    public void Get(string? machine, string? cpu, string expectedMachine, string expectedCpu)
    {
        var target = Target.Get(machine, cpu);
        Assert.AreEqual((expectedMachine, expectedCpu, false), (target.Machine.Name, target.Cpu.Name, target.FromSource));
    }

    [TestMethod]
    [DataRow("", "CommanderX16", "WDC65c02")]
    [DataRow(".machine CommanderX16R42", "CommanderX16", "WDC65c02")]
    [DataRow("nop\n  .cpu name=65c816 ; one\n.machine CommanderX16", "CommanderX16", "WDC65c816")]
    [DataRow(".cpu WDC65c816", "NoMachine", "WDC65c816")]
    [DataRow("; .cpu WDC65c816", "CommanderX16", "WDC65c02")]
    public void Find(string source, string expectedMachine, string expectedCpu)
    {
        var target = Target.Find(source.Split('\n'));
        Assert.AreEqual((expectedMachine, expectedCpu, true), (target.Machine.Name, target.Cpu.Name, target.FromSource));
    }

    [TestMethod]
    public void AnUnknownName_SaysWhatThereIs()
    {
        StringAssert.Contains(Assert.ThrowsExactly<ArgumentException>(() => Target.Get("C64", null)).Message, "CommanderX16");
        StringAssert.Contains(Assert.ThrowsExactly<ArgumentException>(() => Target.Get(null, "Z80")).Message, "WDC65c816");
    }

    // nothing in the source has to say
    [TestMethod]
    public async Task TheProjectSays()
    {
        var result = await Build("rep #$20\nlda #1\nsta VERA:CTRL", Target.Get(null, "WDC65c816"));

        CollectionAssert.AreEqual(new byte[] { 0xc2, 0x20, 0xa9, 0x01, 0x00, 0x8d, 0x25, 0x9f }, result.Data["Main"].ToArray()[2..]);
        Assert.AreEqual("WDC65c816", result.State.Cpu.Name);
    }

    [TestMethod]
    public async Task TheSourceCanAgree() =>
        await Build(".machine CommanderX16R42\n.cpu 65c816\nxba", Target.Get("CommanderX16", "WDC65c816"));

    [TestMethod]
    public async Task TheSourceCantDisagree()
    {
        await Fails(".cpu WDC65c816\nxba", Target.Get(null, null), "being built for the WDC65c02", "Put \"cpu\": \"WDC65c816\" in the project file.");
        await Fails(".machine CommanderX16\nnop", Target.Get("NoMachine", null), "being built for the NoMachine", "Put \"machine\": \"CommanderX16\" in the project file.");
        await Fails(".cpu WDC65c02\n.cpu WDC65c816\nnop", null, "already set to WDC65c02");
    }

    // code for another CPU says which, and how to change it
    [TestMethod]
    public async Task CodeForAnotherCpu_SaysWhich()
    {
        await Fails("xba", null, "The WDC65c02 doesn't have 'xba', but the WDC65c816 does. Put '.cpu WDC65c816' at the top.");
        await Fails("xba", Target.Get(null, null), "Put \"cpu\": \"WDC65c816\" in the project file.");
        await Fails("lda [$12]", null, "The WDC65c02 doesn't have 'lda [$12]', but the WDC65c816 does.");
        await Fails("lda $12,s", null, "The WDC65c02 doesn't have 'lda $12,s', but the WDC65c816 does.");
        await Fails("lda ($12),z", null, "but the CSG65ce02 does");
        await Fails("rmb0 $12", Target.Get(null, "65c816"), "The WDC65c816 doesn't have 'rmb0', but the WDC65c02 and CSG65ce02 do.");
        await Fails(".a16", null, "'a16' is for the WDC65c816, but this is being built for the WDC65c02.");
        await Fails("abc", null, "Unknown opcode abc");
        await Fails("lda ($12", null, "Cannot compile line '($12'");
    }

    // it was looking at the opcode rather than the offset
    [TestMethod]
    [DataRow(".org $10f0\nbne there\nnop\n.there:\nstp", 0)]
    [DataRow(".org $10fd\nbne there\nnop\n.there:\nstp", 1)]
    [DataRow(".org $1100\nbbr0 $12, there\n.there:\nstp", 0)]
    public async Task BranchOverPage(string code, int expected) =>
        Assert.AreEqual(expected, (await Build(code, null, new CompileOptions { WarnOnBranchOverPage = true })).State.Warnings.Count(i => i.GetType().Name == "BranchOverPageWarning"));
}
