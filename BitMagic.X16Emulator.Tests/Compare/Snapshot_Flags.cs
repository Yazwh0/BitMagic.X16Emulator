using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Snapshot;

[TestClass]
public class SnapshotTests_Flags
{
    [TestMethod]
    public async Task ExpectedFlagCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                sec
                stp").Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia().CanChange(CpuFlags.Carry).AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task UnexpectedFlagCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                sec
                stp").Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        var exceptionHit = false;
        try
        {
            snapshot.Compare().IgnoreVia().AssertNoOtherChanges();
        }
        catch(AssertFailedException)
        {
            exceptionHit = true;
        }

        Assert.IsTrue(exceptionHit);
    }

    [TestMethod]
    public async Task ExpectedFlagDecimal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                sed
                stp").Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia().CanChange(CpuFlags.Decimal).AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task UnexpectedFlagDecima()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                sed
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
    public async Task ExpectedFlagInterruptDisable()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                sei
                stp").Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia().CanChange(CpuFlags.InterruptDisable).AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task UnexpectedFlagInterruptDisable()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                sei
                stp").Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        var exceptionHit = false;
        try
        {
            snapshot.Compare().AssertNoOtherChanges();
        }
        catch (AssertFailedException)
        {
            exceptionHit = true;
        }

        Assert.IsTrue(exceptionHit);
    }
}