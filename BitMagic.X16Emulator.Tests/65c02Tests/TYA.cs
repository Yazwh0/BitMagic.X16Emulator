using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class TYA
{
    [TestMethod]
    public async Task Tya()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tya
                stp")
            .Setup(e => e.Y = 2)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x98, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x02, 0x00, 0x02, 0x812, 2);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Tya_PreserveFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tya
                stp")
            .Setup(e =>
            {
                e.Y = 2;
                e.InterruptDisable = true;
                e.Carry = true;
                e.Decimal = true;
                e.Overflow = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertFlags(false, false, true, true, true, true);
    }

    [TestMethod]
    public async Task Tya_ToZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tya
                stp")
            .Setup(e =>
            {
                e.A = 1;
                e.Y = 0;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x98, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 2);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Tya_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tya
                stp")
            .Setup(e => e.Y = 0xa0)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x98, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0xa0, 0x00, 0xa0, 0x812, 2);
        emulator.AssertFlags(false, true, false, false);
    }
}
