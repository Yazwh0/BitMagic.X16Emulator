using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

// Spaces are removed from an opcode's parameters so the addressing mode templates match, but not
// from inside a character literal - `#' '` used to become `#''`, an empty literal.
[TestClass]
public class CharacterLiterals
{
    [TestMethod]
    public async Task Space()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #' '
                stp").Run();

        run.Compare()
            .Is(Registers.A, 0x20)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Space_Compare()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #$20
                cmp #' '
                stp").Run();

        run.Compare()
            .Is(Registers.A, 0x20)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Letter_WithSpacesAroundIt()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda # 'a' + 1
                stp").Run();

        run.Compare()
            .Is(Registers.A, 0x62)
            .AssertNoOtherChangesExceptIo();
    }
}
