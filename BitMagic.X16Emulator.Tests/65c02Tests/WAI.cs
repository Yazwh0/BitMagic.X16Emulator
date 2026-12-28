using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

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

        // emulation
        Assert.IsTrue(emulator.Clock > 0x1000);         // we're waiting for an interrupt, so this will take some time
        emulator.AssertState(0x01, 0x00, 0x00, 0x901);
        emulator.AssertFlags(false, false, false, false, true, Interrupt: true);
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

        // emulation
        Assert.IsTrue(emulator.Clock > 0x1000);         // we're waiting for an interrupt, so this will take some time
        emulator.AssertState(0x01, 0x00, 0x00, 0x81a);
        emulator.AssertFlags(false, false, false, false, true, Interrupt: true);
    }
}