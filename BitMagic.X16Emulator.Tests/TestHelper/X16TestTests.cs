using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.TestHelper;

[TestClass]
public class X16TestTests
{
    private const string Counter = /*lang=bmasm*/ @"
                .machine CommanderX16R40
                .org $810
                lda #1
                sta counter
                stp

                inc counter
                stp

                inc counter
                stp

.counter:
                .byte 0
                .proc player
.x:
                .word $1234
                .endproc";

    [TestMethod]
    public async Task Names_ReadByName()
    {
        using var run = await X16Test.Code(Counter).Run();

        Assert.AreEqual(1, run.Byte("counter"));
        Assert.AreEqual(0x1234, run.Word("player:x"));
        Assert.AreEqual(run.Address("counter") + 1, run.Address("player:x"));
        Assert.AreEqual(run.Address("counter") + 3, run.Evaluate("player:x + 2"));
        Assert.AreEqual(0x9f23, run.Address("DATA0")); // the machine's names too
    }

    [TestMethod]
    public async Task Names_FullName()
    {
        using var run = await X16Test.Code(Counter).Run();

        Assert.AreEqual(run.Address("counter"), run.Address("App:Main:counter"));
    }

    [TestMethod]
    public async Task Names_MissingFails()
    {
        using var run = await X16Test.Code(Counter).Run();

        var e = Assert.ThrowsExactly<AssertFailedException>(() => run.Address("nothing"));
        StringAssert.Contains(e.Message, "'nothing' isn't a name in the build");
    }

    [TestMethod]
    public async Task Compare_ByName()
    {
        using var run = await X16Test.Code(Counter).Run();

        run.Run();

        run.Compare()
            .Is("counter", 2)
            .IgnoreVera().IgnoreVia().AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task Compare_ByName_WrongValueFails()
    {
        using var run = await X16Test.Code(Counter).Run();

        run.Run();

        Assert.ThrowsExactly<AssertFailedException>(() =>
            run.Compare().Is("counter", 3).IgnoreVera().IgnoreVia().AssertNoOtherChanges());
    }

    [TestMethod]
    public async Task Compare_WordByName()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                lda #$cd
                sta value
                lda #$ab
                sta value + 1
                stp
.value:
                .word 0").Run();

        run.Run();

        run.Compare()
            .IsWord("value", 0xabcd)
            .CanChange(Registers.A).IgnoreNumericCpuFlags()
            .IgnoreVera().IgnoreVia().AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task Compare_BankedByName()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .const banked $a010
                .org $810
                lda #3
                sta RAM_BANK
                stp
                lda #7
                sta banked
                stp").Run();

        run.Run();

        run.Compare()
            .Is("banked", 7)
            .CanChange(Registers.A)
            .IgnoreVera().IgnoreVia().AssertNoOtherChanges();

        Assert.AreEqual(7, run.Emulator.RamBank[3 * 0x2000 + 0x10]);
    }

    [TestMethod]
    public async Task State_CarriesOn()
    {
        using var setup = await X16Test.Code(Counter).Run();
        var state = setup.SaveState();

        using var first = await X16Test.From(state).Run();
        using var second = await X16Test.From(state).Run();

        // each starts from the same point, and the names come with the state
        Assert.AreEqual(2, first.Byte("counter"));
        Assert.AreEqual(2, second.Byte("counter"));

        first.Compare().Is("counter", 2).IgnoreVera().IgnoreVia().AssertNoOtherChanges();

        // the state doesn't change when the run it came from carries on
        setup.Run().Run();
        Assert.AreEqual(3, setup.Byte("counter"));
        using var again = await X16Test.From(state).Run();
        Assert.AreEqual(2, again.Byte("counter"));
    }

    [TestMethod]
    public async Task State_WithNewCode()
    {
        using var setup = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #$42
                sta $9000
                stp").Run();

        using var run = await X16Test.From(setup.SaveState()).WithCode(@"
                .machine CommanderX16R40
                .org $810
                lda $9000
                sta copy
                stp
.copy:
                .byte 0").Run();

        Assert.AreEqual(0x42, run.Byte("copy"));
        Assert.AreEqual(0x42, run.Emulator.A);
    }

    [TestMethod]
    public async Task Snapshot_RoundTrip()
    {
        using var setup = await X16Test.Code(Counter).Run();

        var filename = Path.Combine(Path.GetTempPath(), "BitMagic.Tests", Guid.NewGuid().ToString("N") + ".x16snap");
        setup.SaveToFile(filename);

        try
        {
            using var run = await X16Test.FromSnapshot(filename).Run();

            Assert.AreEqual(2, run.Emulator.Memory[setup.Address("counter")]);
        }
        finally
        {
            File.Delete(filename);
        }
    }

    [TestMethod]
    public async Task Snapshot_DifferentRomFails()
    {
        using var setup = await X16Test.Code(Counter).Run();

        var folder = Path.Combine(Path.GetTempPath(), "BitMagic.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var snapshot = Path.Combine(folder, "test.x16snap");
        var rom = Path.Combine(folder, "rom.bin");

        setup.SaveToFile(snapshot);
        File.WriteAllBytes(rom, Enumerable.Repeat((byte)0xea, 0x4000).ToArray());

        try
        {
            var e = await Assert.ThrowsExactlyAsync<AssertFailedException>(() => X16Test.FromSnapshot(snapshot).WithRom(rom).Run());
            StringAssert.Contains(e.Message, "different ROM");
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [TestMethod]
    public async Task Template_Names()
    {
        using var run = await X16Test.Template(@"
                .machine CommanderX16R40
                .org $810
                .proc main
                ldx #@(2 + 3)
                stx value
                stp
.value:
                .byte 0
                .endproc").Run();

        Assert.AreEqual(5, run.Byte("main:value"));
    }

    // a new MSTest project runs its tests in parallel
    [TestMethod]
    public async Task Templates_InParallel()
    {
        var runs = await Task.WhenAll(Enumerable.Range(1, 8).Select(i => Task.Run(() => X16Test.Template($$"""
            import BM="BM.bmasm";
            .machine CommanderX16R40
            .org $810
                lda #@({{i}} * 2)
                stp
            """).Run())));

        CollectionAssert.AreEqual(new[] { 2, 4, 6, 8, 10, 12, 14, 16 }, runs.Select(i => (int)i.Emulator.A).ToArray());

        foreach (var run in runs)
            run.Dispose();
    }
}
