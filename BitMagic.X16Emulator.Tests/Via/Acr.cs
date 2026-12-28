using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Via;

[TestClass]
public class Acr
{
    [TestMethod]
    public async Task Acr_Timer1Continous()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta V_ACR
                stp")
            .Setup(e => e.A = 0x40)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x40, emulator.Memory[0x9f0b]);
        Assert.IsTrue(emulator.Via.Timer1_Continous);
    }

    [TestMethod]
    public async Task Acr_Timer1Pb7()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta V_ACR
                stp")
            .Setup(e => e.A = 0x80)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x80, emulator.Memory[0x9f0b]);
        Assert.IsTrue(emulator.Via.Timer1_Pb7);
    }

    [TestMethod]
    public async Task Acr_Timer2Pulse()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta V_ACR
                stp")
            .Setup(e => e.A = 0x20)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x20, emulator.Memory[0x9f0b]);
        Assert.IsTrue(emulator.Via.Timer2_PulseCount);
    }
}