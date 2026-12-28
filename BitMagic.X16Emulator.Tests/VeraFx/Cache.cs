using Microsoft.VisualStudio.TestTools.UnitTesting;
using BitMagic.X16Emulator.Snapshot;

namespace BitMagic.X16Emulator.Tests.Vera.Fx;

[TestClass]
public class Cache
{
    [TestMethod]
    public async Task SetIndex()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                lda #%00001000  ; 4 -- so byte 2
                sta FX_MULT
                stp")
            .Setup(e =>
            {
                e.Vera.DcSel = 0x02;
                e.VeraFx.CacheIndex = 0;
            })
            .Run();
        var emulator = run.Emulator;
        var snapshot = run.Snapshot;

        snapshot.Snap();
        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .CanChange(Registers.A)
            .AssertNoOtherChanges();

        Assert.AreEqual(0x04, emulator.VeraFx.CacheIndex);
        Assert.AreEqual(0x10, emulator.VeraFx.CacheShift);
    }

    [TestMethod]
    public async Task FillDirect()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                sta FX_CACHE_L
                inc
                sta FX_CACHE_M
                inc
                sta FX_CACHE_H
                inc
                sta FX_CACHE_U
                stp")
            .Setup(e =>
            {
                e.A = 0x01;
                e.Vera.DcSel = 0x06;
                e.VeraFx.CacheIndex = 0;
                e.VeraFx.CacheWrite = false;
                e.VeraFx.TwoByteCacheIncr = false;
            })
            .Run();
        var emulator = run.Emulator;
        var snapshot = run.Snapshot;

        snapshot.Snap();
        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.A, 0x04)
            .AssertNoOtherChanges();

        Assert.AreEqual(0x04030201u, emulator.VeraFx.Cache);
    }

    [TestMethod]
    public async Task FillVram()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                lda DATA0
                lda DATA0
                lda DATA0
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.VeraFx.CacheIndex = 0;
                e.VeraFx.Cachefill = true;
                e.VeraFx.TwoByteCacheIncr = false;

                e.Vera.Vram[0x00] = 0x01;
                e.Vera.Vram[0x01] = 0x02;
                e.Vera.Vram[0x02] = 0x03;
                e.Vera.Vram[0x03] = 0x04;
                e.Vera.Data0_Address = 0x00000;
                e.Vera.Data0_Step = 0x01;
            })
            .Run();
        var emulator = run.Emulator;
        var snapshot = run.Snapshot;

        snapshot.Snap();
        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.A, 0x04)
            .Is(MemoryAreas.Ram, 0x9f20, 0x04)
            .Is(MemoryAreas.Ram, 0x9f23, 0x00) // next read is 0
            .AssertNoOtherChanges();

        Assert.AreEqual(0x04030201u, emulator.VeraFx.Cache);
    }

    [TestMethod]
    public async Task FillVram_Index()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                lda DATA0
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.VeraFx.CacheIndex = 4; // nibble based
                e.VeraFx.Cachefill = true;
                e.VeraFx.TwoByteCacheIncr = false;

                e.Vera.Vram[0x00] = 0x01;
                e.Vera.Vram[0x01] = 0x02;
                e.Vera.Vram[0x02] = 0x03;
                e.Vera.Vram[0x03] = 0x04;
                e.Vera.Data0_Address = 0x00000;
                e.Vera.Data0_Step = 0x01;
            })
            .Run();
        var emulator = run.Emulator;
        var snapshot = run.Snapshot;

        snapshot.Snap();
        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .CanChange(Registers.A)
            .IgnoreVera()
            .AssertNoOtherChanges();

        Assert.AreEqual(0x02010000u, emulator.VeraFx.Cache);
    }
}