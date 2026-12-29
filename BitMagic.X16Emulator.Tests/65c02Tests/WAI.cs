using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class WAI
{
    [TestMethod]
    public async Task Interrupts_Enabled()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                sta ISR             ; clear VSYNC first: VERA sets it every frame, whatever IEN says
                sta IEN 
                wai            
                stp

                .org $900
                stp")
            .Setup(e =>
            {
                e.InterruptDisable = false;
                e.InterruptHit = InterruptSource.None;
                e.InterruptMask = InterruptSource.None;

                e.RomBank[0x3ffe] = 0x00;
                e.RomBank[0x3fff] = 0x09;
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fb, [0x20, 0x19, 0x08]) // the flags and PC
            .Is(Registers.A, 0x01)
            .Is(Registers.Sp, 0x1fa)
            .Flags(CpuFlags.InterruptDisable)
            .InterruptLines(irq: true)
            .StoppedAt(0x901)
            .AssertNoOtherChangesExceptIo();

        Assert.IsTrue(emulator.Clock > 0x1000);         // we're waiting for an interrupt, so this will take some time
    }

    [TestMethod]
    public async Task Interrupts_Disabled()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                sta ISR             ; clear VSYNC first: VERA sets it every frame, whatever IEN says
                sta IEN
                wai            
                stp

                .org $900
                stp")
            .Setup(e =>
            {
                e.InterruptDisable = true;
                e.InterruptHit = InterruptSource.None;
                e.InterruptMask = InterruptSource.None;

                e.RomBank[0x3ffe] = 0x00;
                e.RomBank[0x3fff] = 0x09;
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(Registers.A, 0x01)
            .Flags(CpuFlags.InterruptDisable)
            .InterruptLines(irq: true)
            .StoppedAt(0x81a)
            .AssertNoOtherChangesExceptIo();

        Assert.IsTrue(emulator.Clock > 0x1000);         // we're waiting for an interrupt, so this will take some time
    }
}