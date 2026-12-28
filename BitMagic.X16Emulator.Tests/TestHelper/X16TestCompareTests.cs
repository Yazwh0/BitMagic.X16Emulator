using BitMagic.X16Emulator.Snapshot;
using BitMagic.X16Emulator.TestHelper;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

// The checks that cover several things at once, that they pass when they should and, more to the point, fail
[TestClass]
public class X16TestCompareTests
{
    private static Task<X16TestRun> Run(string code) => X16Test.Code($@"
                .machine CommanderX16R40
                .org $810
                {code}
                stp").Run();

    private static void Fails(string message, Action check)
    {
        var e = Assert.ThrowsExactly<AssertFailedException>(check);
        StringAssert.Contains(e.Message, message);
    }

    [TestMethod]
    public async Task Flags_Set()
    {
        using var run = await Run("sec\nlda #0");
        run.Compare().Flags(CpuFlags.Zero, CpuFlags.Carry).AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Flags_Missing()
    {
        using var run = await Run("sec\nlda #0");
        Fails("Zero", () => run.Compare().Flags(CpuFlags.Carry).Assert());
    }

    [TestMethod]
    public async Task Flags_NotSet()
    {
        using var run = await Run("sec\nlda #0");
        Fails("Negative", () => run.Compare().Flags(CpuFlags.Zero, CpuFlags.Carry, CpuFlags.Negative).Assert());
    }

    [TestMethod]
    public async Task Flags_NoneSet()
    {
        using var run = await Run("lda #1");
        run.Compare().Flags().Assert();

        using var carry = await Run("sec");
        Fails("Carry", () => carry.Compare().Flags().Assert());
    }

    [TestMethod]
    public async Task Flags_Break()
    {
        using var run = await Run("nop");
        Assert.ThrowsExactly<ArgumentException>(() => run.Compare().Flags(CpuFlags.Break));
    }

    [TestMethod]
    public async Task StoppedAt()
    {
        using var run = await Run("lda #1\nnop");
        run.Compare().StoppedAt(0x814, cycles: 4).Assert();
    }

    [TestMethod]
    public async Task StoppedAt_Wrong()
    {
        using var run = await Run("lda #1\nnop");
        var compare = run.Compare();
        Fails("Stopped at $0814, not $0815", () => compare.StoppedAt(0x815).Assert());

        using var cycles = await Run("lda #1\nnop");
        Fails("Took 4 cycles, not 5", () => cycles.Compare().StoppedAt(0x814, cycles: 5).Assert());
    }

    [TestMethod]
    public async Task StoppedAt_CountsFromTheLastRun()
    {
        using var run = await Run("lda #1\nnop\nstp\nnop");
        run.Run().Compare().StoppedAt(0x816, cycles: 2).Assert();
    }

    [TestMethod]
    public async Task InterruptLines()
    {
        using var run = await Run("nop");
        run.Compare().InterruptLines().Assert();
        Fails("IRQ line is not held", () => run.Compare().InterruptLines(irq: true).Assert());

        run.Emulator.Nmi = true;
        run.Compare().InterruptLines(nmi: true).Assert();
        Fails("NMI line is held", () => run.Compare().InterruptLines().Assert());
    }

    private const string SetPort = "stz CTRL\nlda #$34\nsta ADDRx_L\nlda #$12\nsta ADDRx_M\n";

    [TestMethod]
    [DataRow("$11", 1)]
    [DataRow("$19", -1)]
    [DataRow("$b1", 40)]
    [DataRow("$f9", -640)]
    [DataRow("$01", 0)]
    [DataRow("$09", 0)]
    public async Task Data0(string high, int step)
    {
        using var run = await Run(SetPort + $"lda #{high}\nsta ADDRx_H");
        run.Compare().Data0(0x11234, step: step, reads: 0).Assert();
    }

    [TestMethod]
    public async Task Data0_Wrong()
    {
        using var run = await Run(SetPort + "lda #$11\nsta ADDRx_H");
        Fails("DATA0 is at $11234, not $11235", () => run.Compare().Data0(0x11235).Assert());
        Fails("DATA0 steps by 1, not 2", () => run.Compare().Data0(0x11234, step: 2).Assert());
        Fails("9F23", () => run.Compare().Data0(0x11234, reads: 1).Assert());

        run.Emulator.Memory[0x9f21] = 0;
        Fails("9F21", () => run.Compare().Data0(0x11234, step: 1).Assert());
        run.Emulator.Memory[0x9f21] = 0x12;
        run.Emulator.Memory[0x9f22] = 0x21;
        Fails("doesn't step by 1", () => run.Compare().Data0(0x11234, step: 1).Assert());
    }

    [TestMethod]
    public async Task Data1_LeavesTheRegistersToTheOtherPort()
    {
        using var run = await Run("lda #1\nsta CTRL\nlda #$34\nsta ADDRx_L\nlda #$20\nsta ADDRx_H\nstz CTRL");
        run.Compare().Data1(0x00034, step: 2).Data0(0, step: 0).Assert();
        Fails("DATA1 is at", () => run.Compare().Data1(0).Assert());
    }

    [TestMethod]
    public async Task ExceptIo()
    {
        using var run = await Run("stz $9f20\nlda #$12\nsta $9f20\nsta $9f61\nsta $9fe7");
        run.Compare().Is(Registers.A, 0x12).AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    [DataRow("$9eff")]
    [DataRow("$400")]
    public async Task ExceptIo_StillFindsTheRest(string address)
    {
        using var run = await Run($"lda #$12\nsta {address}\nsta $9f20");
        Fails("Unexpected Changes", () => run.Compare().Is(Registers.A, 0x12).AssertNoOtherChangesExceptIo());
    }

    [TestMethod]
    public async Task ExceptIo_CanStillCheckARegister()
    {
        using var run = await Run("lda #$12\nsta $9f20");
        Fails("9F20", () => run.Compare().Is(Registers.A, 0x12).Is(MemoryAreas.Ram, 0x9f20, 0x13).AssertNoOtherChangesExceptIo());
    }

    // a change that runs from RAM into the I/O registers is split, not all ignored
    [TestMethod]
    [DataRow(0x9efc, 5)]
    [DataRow(0x9ef0, 40)]
    public async Task IgnoreIo_SplitsARange(int start, int length)
    {
        using var run = await Run("nop");
        run.Snapshot.Snap();
        for (var i = 0; i < length; i++)
            run.Emulator.Memory[start + i] = 0x55;

        var left = run.Compare().IgnoreIo().Changes.SelectMany(i => i switch
        {
            MemoryRangeChange range => Enumerable.Range(range.Start, range.End - range.Start + 1),
            MemoryChange change => [change.Address],
            _ => []
        }).Order().ToArray();

        CollectionAssert.AreEqual(Enumerable.Range(start, 0x9f00 - start).ToArray(), left);
    }
}
