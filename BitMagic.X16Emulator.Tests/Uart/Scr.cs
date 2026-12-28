using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Uart;

[TestClass]
public class Scr
{
    // SCR ($9fe7) is a plain scratch register: the 16550 has no functional use for it,
    // it just has to store whatever byte the CPU writes and hand it back on read. The
    // dispatch entries are io_r_readmemory / io_w_unsupported (both no-ops), so the CPU's
    // write lands in memory and nothing touches it after -- unlike the write-only UART
    // registers, which restore the previous value.

    [TestMethod]
    public async Task Scr_HoldsWrittenValue()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #$5a
                sta $9fe7
                lda #$00       ; clobber A so the readback is meaningful
                lda $9fe7
                stp")
            .Wifi()
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x9fe7, 0x5a)
            .Is(Registers.A, 0x5a)
            .StoppedAt(0x81b)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Scr_HoldsFullByte()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #$ff
                sta $9fe7
                lda #$00
                lda $9fe7
                stp")
            .Wifi()
            .Run();

        run.Compare()
            .Is(Registers.A, 0xff)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x81b)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Scr_SecondWriteReplacesTheFirst()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #$5a
                sta $9fe7
                lda #$a5
                sta $9fe7
                lda #$00
                lda $9fe7
                stp")
            .Wifi()
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x9fe7, 0xa5)
            .Is(Registers.A, 0xa5)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x820)
            .AssertNoOtherChangesExceptIo();
    }
}
