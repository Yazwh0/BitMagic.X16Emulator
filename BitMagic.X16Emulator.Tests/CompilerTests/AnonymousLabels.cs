using BitMagic.X16Emulator.Snapshot;
using BitMagic.Compiler.Exceptions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class AnonymousLabels
{
    // `.: bne -` puts an anonymous label on the bne's own address before resolving "-". Backwards,
    // that label is the loop the bne is in, so "-" matches it rather than the earlier nop label.
    [TestMethod]
    public async Task SharedOpcode_Backward_ReferencesSelf()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
            .: nop
            .: bne -
                stp")
            .Setup(e =>
            {
                e.Zero = true; // the branch isn't taken, otherwise it would loop forever
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x811, 0xd0)
            .Is(MemoryAreas.Ram, 0x812, 0xfe) // offset back to $811
            .StoppedAt(0x814, cycles: 4) // nop(2) + bne not taken(2)
            .AssertNoOtherChangesExceptIo();
    }

    // Same bug, forward direction: `.: bne +` puts the anonymous label on bne's own address
    // before resolving "+". Before the fix, "+" matched that same label instead of the next one.
    [TestMethod]
    public async Task SharedOpcode_Forward_DoesNotReferenceSelf()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
            .: bne +
                stp
            .: nop
                stp")
            .Setup(e =>
            {
                e.Zero = false; // ensure the branch is taken
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xd0)
            .Is(MemoryAreas.Ram, 0x811, 0x01) // offset forward to $813
            .Flags()
            .StoppedAt(0x815, cycles: 5) // bne taken(3) + nop(2)
            .AssertNoOtherChangesExceptIo();
    }

    // With no other anonymous label, the label is unique so is resolved explicitly rather than as an
    // ambiguous label; backwards it still matches its own line, giving a jump to itself.
    [TestMethod]
    public async Task SharedOpcode_Backward_NoOtherLabel_ReferencesSelf()
    {
        // the stp stops the emulation before the jmp, which would otherwise loop forever
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
            .: jmp -").Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x4c, emulator.Memory[0x811]); // jmp $0811
        Assert.AreEqual(0x11, emulator.Memory[0x812]);
        Assert.AreEqual(0x08, emulator.Memory[0x813]);
    }

    // Forwards a label never matches its own line, so with no later label it is a compile error.
    [TestMethod]
    public async Task SharedOpcode_Forward_NoOtherLabel_ThrowsOnCompile()
    {
        await Assert.ThrowsExactlyAsync<RelativeLabelException>(() =>
            X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
            .: bne +
                stp").Run());
    }
}
