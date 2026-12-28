using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Uart;

[TestClass]
public class Ier
{
    [TestMethod]
    public async Task Ier_RdaOnly()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #%00000001
                sta $9fe1
                stp")
            .Wifi()
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(Registers.A, 0x01)
            .StoppedAt(0x816)
            .AssertNoOtherChangesExceptIo();

        Assert.IsTrue(emulator.Uart.InterruptRdaEnabled);
        Assert.IsFalse(emulator.Uart.InterruptThreEnabled);
    }

    [TestMethod]
    public async Task Ier_ThreOnly()
    {
        // SEI first -- the outbound FIFO starts genuinely idle (uart_init seeds
        // IIR_THRE), so enabling THRE here correctly asserts the interrupt for real
        // immediately (see Outbound_ThreInterrupt_ClearsWhenByteQueuedAndReassertsOnceDrained).
        // This test only cares about the enabled-flag readback, not real IRQ delivery,
        // and there's no vector table set up here, so the CPU must never actually act
        // on the pending IRQ.
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sei
                lda #%00000010
                sta $9fe1
                stp")
            .Wifi()
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(Registers.A, 0x02)
            .Flags(CpuFlags.InterruptDisable)
            .StoppedAt(0x817)
            .AssertNoOtherChangesExceptIo();

        Assert.IsFalse(emulator.Uart.InterruptRdaEnabled);
        Assert.IsTrue(emulator.Uart.InterruptThreEnabled);
    }

    [TestMethod]
    public async Task Ier_Both()
    {
        // SEI first -- same reasoning as Ier_ThreOnly: enabling THRE while the outbound
        // FIFO is idle now correctly asserts the interrupt for real, and this test only
        // cares about the enabled-flag readback.
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sei
                lda #%00000011
                sta $9fe1
                stp")
            .Wifi()
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(Registers.A, 0x03)
            .Flags(CpuFlags.InterruptDisable)
            .StoppedAt(0x817)
            .AssertNoOtherChangesExceptIo();

        Assert.IsTrue(emulator.Uart.InterruptRdaEnabled);
        Assert.IsTrue(emulator.Uart.InterruptThreEnabled);
    }

    [TestMethod]
    public async Task Ier_Neither()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #%00000000
                sta $9fe1
                stp")
            .Wifi()
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x816)
            .AssertNoOtherChangesExceptIo();

        Assert.IsFalse(emulator.Uart.InterruptRdaEnabled);
        Assert.IsFalse(emulator.Uart.InterruptThreEnabled);
    }

    [TestMethod]
    public async Task Ier_TopFourBitsAreNotStored()
    {
        // Unlike $9fe2 (FCR/IIR), IER genuinely is read == write -- there's no separate
        // register hiding behind the same address, so a write should still be visible on
        // a subsequent read (this only applies with DLAB clear; with the divisor latch
        // enabled, $9fe1 is the divisor MSB instead and the full byte is meaningful).
        // But real IER only implements the low 4 bits (RDA/THRE enables here, plus two
        // more not modelled); the top 4 bits are unused and must read back as 0
        // regardless of what the CPU wrote into them.
        // SEI first -- the low nibble here also enables THRE, and the outbound FIFO
        // starts genuinely idle, so this would otherwise fire a real interrupt (see
        // Ier_ThreOnly). This test only cares about the stored bits, not IRQ delivery.
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sei
                lda #%11110011
                sta $9fe1      ; IER: top nibble set, should be masked off on readback
                stp")
            .Wifi()
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(Registers.A, 0xf3)
            .Flags(CpuFlags.Negative, CpuFlags.InterruptDisable)
            .StoppedAt(0x817)
            .AssertNoOtherChangesExceptIo();

        Assert.IsTrue(emulator.Uart.InterruptRdaEnabled);
        Assert.IsTrue(emulator.Uart.InterruptThreEnabled);
        Assert.AreEqual((byte)0b0011, (byte)(emulator.Memory[0x9fe1] & 0b00001111),
            "the low nibble should reflect what was written");
        Assert.AreEqual(0, emulator.Memory[0x9fe1] & 0b11110000,
            "the top 4 bits of IER are unused and must not be stored");
    }
}
