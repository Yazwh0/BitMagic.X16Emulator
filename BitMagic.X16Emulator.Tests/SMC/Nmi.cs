using Microsoft.VisualStudio.TestTools.UnitTesting;
using Silk.NET.Input;

namespace BitMagic.X16Emulator.Tests.Smc;

// The NMI line is driven by the SMC, which holds it for 300ms (x16-smc.ino DoNMI). It's pressed by the I2C command
// $03 $00, the NMI button or Ctrl+Alt+PrtScr. The cpu takes it on the edge, so one press is one NMI.
[TestClass]
public class Nmi
{
    // ~410ms
    private const string Delay = /*lang=bmasm*/ @"
                jsr delay";

    private const string DelayProc = /*lang=bmasm*/ @"
            .proc delay
                lda #10
            .outer:
                ldy #0
            .middle:
                ldx #0
            .inner:
                dex
                bne inner
                dey
                bne middle
                dec
                bne outer
                rts
            .endproc";

    private const string PressNmi = /*lang=bmasm*/ @"
                lda #$00
                ldx #$42
                ldy #$03
                jsr write_byte";

    // the nmi handler counts into $10
    private static Emulator Setup()
    {
        var emulator = new Emulator();
        emulator.RomBank[0x3ffa] = 0x00;
        emulator.RomBank[0x3ffb] = 0x0a;
        return emulator;
    }

    private static async Task Run(Emulator emulator, string code)
    {
        await X16Test.Code($@"
            .machine CommanderX16R42
            .org $810
                {code}
                stp
            {DelayProc}
            {Rtc.I2c}
            .org $a00
                inc $10
                rti").Run(emulator);
    }

    private static void AssertReleased(Emulator emulator)
    {
        Assert.IsFalse(emulator.Nmi, "line released");
        Assert.AreEqual(0ul, emulator.SmcNmiRelease, "smc not holding");
    }

    [TestMethod]
    public async Task I2c_PressesOnce()
    {
        using var emulator = Setup();

        await Run(emulator, PressNmi + Delay);

        Assert.AreEqual(0x01, emulator.Memory[0x10], "nmi count");
        AssertReleased(emulator);
    }

    [TestMethod]
    public async Task I2c_HeldForTheHold()
    {
        using var emulator = Setup();

        await Run(emulator, PressNmi);

        Assert.AreEqual(0x01, emulator.Memory[0x10], "nmi count");
        Assert.IsTrue(emulator.Nmi, "line still held");
        Assert.AreNotEqual(0ul, emulator.SmcNmiRelease);
    }

    [TestMethod]
    public async Task I2c_AfterTheHold_PressesAgain()
    {
        using var emulator = Setup();

        await Run(emulator, PressNmi + Delay + PressNmi + Delay);

        Assert.AreEqual(0x02, emulator.Memory[0x10], "nmi count");
        AssertReleased(emulator);
    }

    // the smc is in a delay while it holds the line, so a second press is lost
    [TestMethod]
    public async Task I2c_WhileHeld_Ignored()
    {
        using var emulator = Setup();

        await Run(emulator, PressNmi + PressNmi + Delay);

        Assert.AreEqual(0x01, emulator.Memory[0x10], "nmi count");
        AssertReleased(emulator);
    }

    [TestMethod]
    public async Task Button_PressesOnce()
    {
        using var emulator = Setup();
        emulator.PressNmiButton();

        await Run(emulator, Delay);

        Assert.AreEqual(0x01, emulator.Memory[0x10], "nmi count");
        AssertReleased(emulator);
    }

    [TestMethod]
    [DataRow(Key.ControlLeft, Key.AltLeft)]
    [DataRow(Key.ControlRight, Key.AltRight)]
    public async Task CtrlAltPrintScreen_PressesOnce(Key ctrl, Key alt)
    {
        using var emulator = Setup();
        emulator.SmcBuffer.KeyDown(ctrl);
        emulator.SmcBuffer.KeyDown(alt);
        var writePosition = emulator.Keyboard_WritePosition;
        emulator.SmcBuffer.KeyDown(Key.PrintScreen);
        emulator.SmcBuffer.KeyUp(Key.PrintScreen);

        Assert.AreEqual(writePosition, emulator.Keyboard_WritePosition, "print screen isn't passed on");

        await Run(emulator, Delay);

        Assert.AreEqual(0x01, emulator.Memory[0x10], "nmi count");
        AssertReleased(emulator);
    }

    [TestMethod]
    public async Task PrintScreen_WithoutCtrlAlt_NoNmi()
    {
        using var emulator = Setup();
        emulator.SmcBuffer.KeyDown(Key.ControlLeft);
        emulator.SmcBuffer.KeyDown(Key.PrintScreen);

        await Run(emulator, "nop");

        Assert.AreEqual(0x00, emulator.Memory[0x10], "nmi count");
        Assert.IsFalse(emulator.Nmi);
    }
}
