using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class DEY
{
    [TestMethod]
    public async Task Dey()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dey
                stp")
            .Setup(e => e.Y = 2)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x88, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x01, 0x812, 2);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Dey_ToZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dey
                stp")
            .Setup(e => e.Y = 1)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x88, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 2);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Dey_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dey
                stp")
            .Setup(e => e.Y = 0xa0)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x88, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x9f, 0x812, 2);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task Dey_ToNegative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dey
                stp")
            .Setup(e => e.Y = 0)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x88, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0xff, 0x812, 2);
        emulator.AssertFlags(false, true, false, false);
    }
}
