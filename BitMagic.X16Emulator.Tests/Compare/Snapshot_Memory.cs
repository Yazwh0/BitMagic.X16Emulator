using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Diagnostics;

namespace BitMagic.X16Emulator.Tests.Snapshot;

[TestClass]
public class SnapshotTests_Memory
{
    [TestMethod]
    public async Task ExpectedMemory()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                stp
                sta $10
                stp").Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia().CanChange(MemoryAreas.Ram, 0x0010).AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task UnexpectedMemory()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                stp
                sta $10
                stp").Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        var exceptionHit = false;
        try
        {
            snapshot.Compare().IgnoreVia().AssertNoOtherChanges();
        }
        catch (AssertFailedException)
        {
            exceptionHit = true;
        }

        Assert.IsTrue(exceptionHit);
    }

    [TestMethod]
    public async Task ExpectedMemoryMultiple()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                stp
                sta $10
                sta $11
                sta $12
                sta $13
                stp").Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare()
            .IgnoreVia()
            .CanChange(MemoryAreas.Ram, 0x0010)
            .CanChange(MemoryAreas.Ram, 0x0011)
            .CanChange(MemoryAreas.Ram, 0x0012)
            .CanChange(MemoryAreas.Ram, 0x0013)
            .AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task UnexpectedMemoryMultiple()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                stp
                sta $10
                sta $11
                sta $12
                sta $13
                stp").Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        var exceptionHit = false;
        var snapshotResult = snapshot.Compare();
        try
        {
            snapshotResult.IgnoreVia().AssertNoOtherChanges();
        }
        catch (AssertFailedException)
        {
            exceptionHit = true;
        }

        Assert.IsTrue(exceptionHit);
        Assert.AreEqual(4, snapshotResult.Changes.Count);
    }

    [TestMethod]
    public async Task UnExpectedMemorySingleSliceTwoRanges()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                stp
                sta $10
                sta $11
                sta $12
                sta $13
                sta $14
                sta $15
                sta $16
                sta $17
                sta $18
                sta $19
                sta $1a
                sta $1b
                sta $1c
                sta $1d
                sta $1e
                sta $1f
                stp").Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        var exceptionHit = false;
        var snapshotResult = snapshot.Compare();
        try
        {
            snapshotResult.IgnoreVia().CanChange(MemoryAreas.Ram, 0x0017)
            .AssertNoOtherChanges();
        }
        catch (AssertFailedException)
        {
            exceptionHit = true;
        }

        Assert.IsTrue(exceptionHit);
        Assert.AreEqual(2, snapshotResult.Changes.Count);

        var first = snapshotResult.Changes[0] as MemoryRangeChange;
        var second = snapshotResult.Changes[1] as MemoryRangeChange;

        Assert.IsNotNull(first);
        Assert.IsNotNull(second);

        Assert.AreEqual(0x0010, first.Start);
        Assert.AreEqual(0x0016, first.End);
        Assert.AreEqual(0x0018, second.Start);
        Assert.AreEqual(0x001f, second.End);
    }

    [TestMethod]
    public async Task UnExpectedMemorySingleSliceTwoValuesAndRange()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                stp
                sta $10
                sta $11
                sta $12
                sta $13
                sta $14
                sta $15
                sta $16
                sta $17
                sta $18
                sta $19
                sta $1a
                sta $1b
                sta $1c
                sta $1d
                sta $1e
                sta $1f
                stp").Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        var exceptionHit = false;
        var snapshotResult = snapshot.Compare();
        try
        {
            snapshotResult.IgnoreVia().CanChange(MemoryAreas.Ram, 0x0012)
                .AssertNoOtherChanges();
        }
        catch (AssertFailedException)
        {
            exceptionHit = true;
        }

        Assert.IsTrue(exceptionHit);
        Assert.AreEqual(3, snapshotResult.Changes.Count);

        var first = snapshotResult.Changes[0] as MemoryChange;
        var second = snapshotResult.Changes[1] as MemoryChange;
        var third = snapshotResult.Changes[2] as MemoryRangeChange;

        Assert.IsNotNull(first);
        Assert.IsNotNull(second);
        Assert.IsNotNull(third);

        Assert.AreEqual(0x0010, first.Address);
        Assert.AreEqual(0x0011, second.Address);
        Assert.AreEqual(0x0013, third.Start);
        Assert.AreEqual(0x001f, third.End);
    }

    [TestMethod]
    public async Task UnExpectedMemorySingleSliceRangeAndTwoValues()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                stp
                sta $10
                sta $11
                sta $12
                sta $13
                sta $14
                sta $15
                sta $16
                sta $17
                sta $18
                sta $19
                sta $1a
                sta $1b
                sta $1c
                sta $1d
                sta $1e
                sta $1f
                stp").Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        var exceptionHit = false;
        var snapshotResult = snapshot.Compare();
        try
        {
            snapshotResult.IgnoreVia().CanChange(MemoryAreas.Ram, 0x001d)
                .AssertNoOtherChanges();
        }
        catch (AssertFailedException)
        {
            exceptionHit = true;
        }

        Assert.IsTrue(exceptionHit);
        Assert.AreEqual(3, snapshotResult.Changes.Count);

        var first = snapshotResult.Changes[0] as MemoryRangeChange;
        var second = snapshotResult.Changes[1] as MemoryChange;
        var third = snapshotResult.Changes[2] as MemoryChange;

        Assert.IsNotNull(first);
        Assert.IsNotNull(second);
        Assert.IsNotNull(third);

        Assert.AreEqual(0x0010, first.Start);
        Assert.AreEqual(0x001c, first.End);
        Assert.AreEqual(0x001e, second.Address);
        Assert.AreEqual(0x001f, third.Address);
    }

    [TestMethod]
    public async Task UnExpectedMemoryRangeSliceTwoValues()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                stp
                sta $10
                sta $11
                sta $12
                sta $13
                sta $14
                sta $15
                sta $16
                sta $17
                sta $18
                sta $19
                sta $1a
                sta $1b
                sta $1c
                sta $1d
                sta $1e
                sta $1f
                stp").Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        var exceptionHit = false;
        var snapshotResult = snapshot.Compare();
        try
        {
            snapshotResult.IgnoreVia().CanChange(MemoryAreas.Ram, 0x0011, 0x001e)
                .AssertNoOtherChanges();
        }
        catch (AssertFailedException)
        {
            exceptionHit = true;
        }

        Assert.IsTrue(exceptionHit);
        Assert.AreEqual(2, snapshotResult.Changes.Count);

        var first = snapshotResult.Changes[0] as MemoryChange;
        var second = snapshotResult.Changes[1] as MemoryChange;

        Assert.IsNotNull(first);
        Assert.IsNotNull(second);

        Assert.AreEqual(0x0010, first.Address);
        Assert.AreEqual(0x001f, second.Address);
    }

    [TestMethod]
    public async Task UnExpectedMemoryRangeSliceTwoRanges()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                stp
                sta $10
                inc
                sta $11
                inc
                sta $12
                inc
                sta $13
                inc
                sta $14
                inc
                sta $15
                inc
                sta $16
                inc
                sta $17
                inc
                sta $18
                inc
                sta $19
                inc
                sta $1a
                inc
                sta $1b
                inc
                sta $1c
                inc
                sta $1d
                inc
                sta $1e
                inc
                sta $1f
                stp").Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        var exceptionHit = false;
        var snapshotResult = snapshot.Compare();
        try
        {
            snapshotResult
                .IgnoreVia()
                .CanChange(Registers.A)
                .CanChange(MemoryAreas.Ram, 0x0015, 0x001a)
                .AssertNoOtherChanges();
        }
        catch (AssertFailedException)
        {
            exceptionHit = true;
        }

        Assert.IsTrue(exceptionHit);
        Assert.AreEqual(2, snapshotResult.Changes.Count);

        var first = snapshotResult.Changes[0] as MemoryRangeChange;
        var second = snapshotResult.Changes[1] as MemoryRangeChange;

        Assert.IsNotNull(first);
        Assert.IsNotNull(second);

        Assert.AreEqual(0x0010, first.Start);
        Assert.AreEqual(0x0014, first.End);
        Assert.AreEqual(0x001b, second.Start);
        Assert.AreEqual(0x001f, second.End);
    }
}