using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Uart;

[TestClass]
public class Fcr
{
    [TestMethod]
    public async Task Fcr_TriggerLevel_1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #%00000000
                sta $9fe2
                stp")
            .Wifi()
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x816)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual(1u, emulator.Uart.FifoTrigger);
    }

    [TestMethod]
    public async Task Fcr_TriggerLevel_4()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #%01000000
                sta $9fe2
                stp")
            .Wifi()
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(Registers.A, 0x40)
            .StoppedAt(0x816)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual(4u, emulator.Uart.FifoTrigger);
    }

    [TestMethod]
    public async Task Fcr_TriggerLevel_8()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #%10000000
                sta $9fe2
                stp")
            .Wifi()
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(Registers.A, 0x80)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x816)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual(8u, emulator.Uart.FifoTrigger);
    }

    [TestMethod]
    public async Task Fcr_TriggerLevel_14()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #%11000000
                sta $9fe2
                stp")
            .Wifi()
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(Registers.A, 0xc0)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x816)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual(14u, emulator.Uart.FifoTrigger);
    }

    [TestMethod]
    public async Task Fcr_DoesNotDisturbIir()
    {
        // $9fe2 is read as IIR, written as FCR -- writing FCR must restore whatever byte
        // was already there (uart_fcr_write's "preserve the current value" behaviour),
        // not leave the CPU's written value sitting in memory.
        // Stage 1: spend the emulator's lazy first-run init (uart_init, called from
        // Core.asm's initial_startup check on the very first Emulate()) before poking
        // memory below -- otherwise uart_init's own IIR seed (IIR_THRE, since the
        // outbound FIFO starts idle) would overwrite the poke before the FCR write
        // under test ever runs.
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Wifi()
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Flags()
            .StoppedAt(0x811)
            .AssertNoOtherChangesExceptIo();

        emulator.Memory[0x9fe2] = 0x01; // pretend RDA is latched in IIR

        var second = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #%11000000
                sta $9fe2
                stp").Run(emulator);

        second.Compare()
            .Is(Registers.A, 0xc0)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x816)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual(14u, emulator.Uart.FifoTrigger);
        Assert.AreEqual((byte)0x01, emulator.Memory[0x9fe2]);
    }
}
