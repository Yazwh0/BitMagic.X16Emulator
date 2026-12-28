using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Snapshot;

[TestClass]
public class SnapshotTests_Registers
{
    [TestMethod]
    public async Task ExpectedRegisterA()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                lda #$10
                stp").Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia().CanChange(Registers.A).AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task UnexpectedRegisterA()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                lda #$10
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
    public async Task ExpectedRegisterX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                ldx #$10
                stp").Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia().CanChange(Registers.X).AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task UnexpectedRegisterX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                ldx #$10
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
    public async Task ExpectedRegisterY()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                ldy #$10
                stp").Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia().CanChange(Registers.Y).AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task UnexpectedRegisterY()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                ldy #$10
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
    public async Task IsRegisterA()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                lda #$10
                stp").Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia().Is(Registers.A, 0x10).AssertNoOtherChanges();
    }


    [TestMethod]
    public async Task IsRegisterAFailure()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                lda #$10
                stp").Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        bool failure = false;
        try
        {
            snapshot.Compare().IgnoreVia().Is(Registers.A, 0x11).AssertNoOtherChanges();
        }
        catch
        {
            failure = true;
        }
        Assert.IsTrue(failure);
    }

    [TestMethod]
    public async Task IsFlagNegative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                lda #$ff
                stp").Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia().CanChange(Registers.A).Is(CpuFlags.Negative, true).AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task IsFlagNegativeFailure()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                lda #$ff
                stp").Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        var failure = false;
        try
        {
            snapshot.Compare().IgnoreVia().CanChange(Registers.A).Is(CpuFlags.Negative, false).AssertNoOtherChanges();
        }
        catch
        {
            failure = true;
        }
        Assert.IsTrue(failure);
    }
}