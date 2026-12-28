using Microsoft.VisualStudio.TestTools.UnitTesting;
using BitMagic.X16Emulator.Snapshot;

namespace BitMagic.X16Emulator.Tests.Vera.Fx;

[TestClass]
public class Multiplier
{
    [TestMethod]
    public async Task SetMultiplierFlag()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                sta FX_MULT
                stp")
            .Setup(e =>
            {
                e.A = 0x10;
                e.Vera.DcSel = 2;
            })
            .Run();
        var emulator = run.Emulator;
        var snapshot = run.Snapshot;

        snapshot.Snap();
        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia().AssertNoOtherChanges();

        Assert.IsTrue(emulator.VeraFx.MultiplierEnable);
    }

    [TestMethod]
    public async Task ClearMultiplierFlag()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                stz FX_MULT
                stp")
            .Setup(e =>
            {
                e.Vera.DcSel = 2;
                e.VeraFx.MultiplierEnable = true;
            })
            .Run();
        var emulator = run.Emulator;
        var snapshot = run.Snapshot;

        snapshot.Snap();
        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia().AssertNoOtherChanges();

        Assert.IsFalse(emulator.VeraFx.MultiplierEnable);
    }

    [TestMethod]
    public async Task ClearAccumulator_FxMult()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                sta FX_MULT
                stp")
            .Setup(e =>
            {
                e.Vera.DcSel = 2;
                e.VeraFx.Accumulator = 1;
                e.A = 0b10000000;
            })
            .Run();
        var emulator = run.Emulator;
        var snapshot = run.Snapshot;

        snapshot.Snap();
        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia().AssertNoOtherChanges();

        Assert.AreEqual(0u, emulator.VeraFx.Accumulator);
    }

    [TestMethod]
    public async Task ClearAccumulator_FxAccumReset()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                lda FX_ACCUM_RESET
                stp")
            .Setup(e =>
            {
                e.Vera.DcSel = 6;
                e.VeraFx.Accumulator = 1;
            })
            .Run();
        var emulator = run.Emulator;
        var snapshot = run.Snapshot;

        snapshot.Snap();
        emulator.EmulateWithTimeout();

        // A contains the 'V' from the Vera version
        snapshot.Compare().IgnoreVia().Is(Registers.A, 0x56).AssertNoOtherChanges();

        Assert.AreEqual(0u, emulator.VeraFx.Accumulator);
    }

    [TestMethod]
    public async Task SetAccumulation_Accumulate()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                sta FX_MULT
                stp")
            .Setup(e =>
            {
                e.Vera.DcSel = 2;
                e.VeraFx.Accumulator = 0;
                e.A = 0b01010000; // accumulate, multiplier on
                e.VeraFx.Cache = 0x01010202;
            })
            .Run();
        var emulator = run.Emulator;
        var snapshot = run.Snapshot;

        snapshot.Snap();
        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia().CanChange(Registers.A).CanChange(CpuFlags.Negative).AssertNoOtherChanges();

        Assert.AreEqual(0x101u * 0x202u, emulator.VeraFx.Accumulator);
    }

    [TestMethod]
    public async Task SetAccumulation_AccumulateAdd()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                sta FX_MULT
                stp")
            .Setup(e =>
            {
                e.Vera.DcSel = 2;
                e.VeraFx.Accumulator = 0x123;
                e.A = 0b01010000; // accumulate, multiplier on
                e.VeraFx.Cache = 0x01010202;
            })
            .Run();
        var emulator = run.Emulator;
        var snapshot = run.Snapshot;

        snapshot.Snap();
        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia().CanChange(Registers.A).CanChange(CpuFlags.Negative).AssertNoOtherChanges();

        Assert.AreEqual(0x101u * 0x202u + 0x123, emulator.VeraFx.Accumulator);
    }


    [TestMethod]
    public async Task SetAccumulation_AccumulateSub()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                sta FX_MULT
                stp")
            .Setup(e =>
            {
                e.Vera.DcSel = 2;
                e.VeraFx.Accumulator = 0x123;
                e.A = 0b01110000; // accumulate, subtract, multiplier on
                e.VeraFx.Cache = 0x01010202;
                e.VeraFx.AccumulateDirection = 0;
            })
            .Run();
        var emulator = run.Emulator;
        var snapshot = run.Snapshot;

        snapshot.Snap();
        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia().CanChange(Registers.A).CanChange(CpuFlags.Negative).AssertNoOtherChanges();

        Assert.AreEqual(unchecked(0x123u - (0x101u * 0x202u)), emulator.VeraFx.Accumulator);
    }

    [TestMethod]
    public async Task ClearAccumulation_Accumulate()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                lda FX_ACCUM_RESET
                stp")
            .Setup(e =>
            {
                e.Vera.DcSel = 6;
                e.VeraFx.Accumulator = 0x123;
            })
            .Run();
        var emulator = run.Emulator;
        var snapshot = run.Snapshot;

        snapshot.Snap();
        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia().CanChange(Registers.A).AssertNoOtherChanges();

        Assert.AreEqual(0u, emulator.VeraFx.Accumulator);
    }

    [TestMethod]
    public async Task SetAccumulation_FxAccum()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                lda FX_ACCUM
                stp")
            .Setup(e =>
            {
                e.Vera.DcSel = 6;
                e.VeraFx.Accumulator = 0;
                e.VeraFx.MultiplierEnable = true;
                e.VeraFx.Cache = 0x01010202;
            })
            .Run();
        var emulator = run.Emulator;
        var snapshot = run.Snapshot;

        snapshot.Snap();
        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia().CanChange(Registers.A).CanChange(CpuFlags.Negative).AssertNoOtherChanges();

        Assert.AreEqual(0x101u * 0x202u, emulator.VeraFx.Accumulator);
    }

    [TestMethod]
    public async Task SetAccumulation_FxAccum_Add()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                lda FX_ACCUM
                stp")
            .Setup(e =>
            {
                e.Vera.DcSel = 6;
                e.VeraFx.Accumulator = 0x123;
                e.VeraFx.MultiplierEnable = true;
                e.VeraFx.Cache = 0x01010202;
            })
            .Run();
        var emulator = run.Emulator;
        var snapshot = run.Snapshot;

        snapshot.Snap();
        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia().CanChange(Registers.A).CanChange(CpuFlags.Negative).AssertNoOtherChanges();

        Assert.AreEqual(0x101u * 0x202u + 0x123u, emulator.VeraFx.Accumulator);
    }

    [TestMethod]
    public async Task SetAccumulation_FxAccum_Neg_Add()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                lda FX_ACCUM
                stp")
            .Setup(e =>
            {
                e.Vera.DcSel = 6;
                e.VeraFx.Accumulator = 0xfffffffe;
                e.VeraFx.MultiplierEnable = true;
                e.VeraFx.Cache = 0xffff0002;
            })
            .Run();
        var emulator = run.Emulator;
        var snapshot = run.Snapshot;

        snapshot.Snap();
        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia().CanChange(Registers.A).CanChange(CpuFlags.Negative).AssertNoOtherChanges();

        Assert.AreEqual(0xfffffffcu, emulator.VeraFx.Accumulator);
    }

    [TestMethod]
    public async Task SetAccumulation_FxAccum_Sub()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                lda FX_ACCUM
                stp")
            .Setup(e =>
            {
                e.Vera.DcSel = 6;
                e.VeraFx.Accumulator = 0x40000;
                e.VeraFx.MultiplierEnable = true;
                e.VeraFx.Cache = 0x01010202;
                e.VeraFx.AccumulateDirection = 1;
            })
            .Run();
        var emulator = run.Emulator;
        var snapshot = run.Snapshot;

        snapshot.Snap();
        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia().CanChange(Registers.A).CanChange(CpuFlags.Negative).AssertNoOtherChanges();

        Assert.AreEqual(0x40000u - 0x101u * 0x202u, emulator.VeraFx.Accumulator);
    }

    // With the multiplier off, accumulating loads the cache into the accumulator. mult_accum.v passes the cache through
    // with OLOAD when the multiplier is off. Not checked on hardware, the official emulator adds the product instead.
    [TestMethod]
    public async Task SetAccumulation_MultiplierOff_LoadsCache()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                lda FX_ACCUM
                stp")
            .Setup(e =>
            {
                e.Vera.DcSel = 6;
                e.VeraFx.Accumulator = 0x123;
                e.VeraFx.MultiplierEnable = false;
                e.VeraFx.Cache = 0x01010202;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.EmulateWithTimeout();

        Assert.AreEqual(0x01010202u, emulator.VeraFx.Accumulator);
    }

    // fxFixed adds the product whether or not the multiplier is on, as the official emulator does
    [TestMethod]
    public async Task SetAccumulation_MultiplierOff_FxFixed_AddsProduct()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                lda FX_ACCUM
                stp")
            .Setup(e =>
            {
                e.FxFixed = true;
                e.Vera.DcSel = 6;
                e.VeraFx.Accumulator = 0x123;
                e.VeraFx.MultiplierEnable = false;
                e.VeraFx.Cache = 0x01010202;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.EmulateWithTimeout();

        Assert.AreEqual(0x101u * 0x202u + 0x123, emulator.VeraFx.Accumulator);
    }

    [TestMethod]
    public async Task SetAccumulatDirection()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                sta FX_MULT
                stp")
            .Setup(e =>
            {
                e.Vera.DcSel = 2;
                e.VeraFx.AccumulateDirection = 0;
                e.A = 0b00100000;
            })
            .Run();
        var emulator = run.Emulator;
        var snapshot = run.Snapshot;

        snapshot.Snap();
        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia().AssertNoOtherChanges();

        Assert.AreEqual(1u, emulator.VeraFx.AccumulateDirection);
    }

    [TestMethod]
    public async Task ClearAccumulatDirection()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                stz FX_MULT
                stp")
            .Setup(e =>
            {
                e.Vera.DcSel = 2;
                e.VeraFx.AccumulateDirection = 1;
            })
            .Run();
        var emulator = run.Emulator;
        var snapshot = run.Snapshot;

        snapshot.Snap();
        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia().AssertNoOtherChanges();

        Assert.AreEqual(0u, emulator.VeraFx.AccumulateDirection);
    }

    [TestMethod]
    public async Task MultiplyWithAccumulatorAdd()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                stz DATA0
                stp")
            .Setup(e =>
            {
                e.VeraFx.AccumulateDirection = 0;
                e.VeraFx.Accumulator = 0x123;
                e.VeraFx.MultiplierEnable = true;
                e.VeraFx.Cache = 0x01010202; // 0x101 * 0x201
                e.VeraFx.CacheWrite = true; // write to vram
                e.Vera.Data0_Address = 0x00;
                (new byte[] { 0xff, 0xff, 0xff, 0xff }).CopyTo(e.Vera.Vram.Slice(0));
            })
            .Run();
        var emulator = run.Emulator;
        var snapshot = run.Snapshot;

        snapshot.Snap();
        emulator.EmulateWithTimeout();

        snapshot.Compare()
                .IgnoreVia()
                .IgnoreVera()
                // 0x101 * 0x201 + 0x123 = 0x20402 + 0x123 = 0x20525
                .Is(MemoryAreas.Vram, 0x0000, new byte[] { 0x25, 0x05, 0x02, 0x00 })
                .AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task MultiplyWithAccumulatorSub()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                stz DATA0
                stp")
            .Setup(e =>
            {
                e.VeraFx.AccumulateDirection = 1;
                e.VeraFx.Accumulator = 0x40000;
                e.VeraFx.MultiplierEnable = true;
                e.VeraFx.Cache = 0x01010202; // 0x101 * 0x201
                e.VeraFx.CacheWrite = true; // write to vram
                e.Vera.Data0_Address = 0x00;
                (new byte[] { 0xff, 0xff, 0xff, 0xff }).CopyTo(e.Vera.Vram.Slice(0));
            })
            .Run();
        var emulator = run.Emulator;
        var snapshot = run.Snapshot;

        snapshot.Snap();
        emulator.EmulateWithTimeout();

        snapshot.Compare()
                .IgnoreVia()
                .IgnoreVera()
                // 0x40000 - 0x101 * 0x201 = 0x40000 - 0x20402 = 0x10402
                .Is(MemoryAreas.Vram, 0x0000, new byte[] { 0xfe, 0xfb, 0x01, 0x00 })
                .AssertNoOtherChanges();
    }
}