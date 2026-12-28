using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class TXA
{
    [TestMethod]
    public async Task Txa()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                txa
                stp")
            .Setup(e => e.X = 2)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x8a, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x02, 0x02, 0x00, 0x812, 2);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Txa_PreserveFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                txa
                stp")
            .Setup(e =>
            {
                e.X = 2;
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
    public async Task Txa_ToZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                txa
                stp")
            .Setup(e =>
            {
                e.A = 1;
                e.X = 0;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x8a, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 2);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Txa_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                txa
                stp")
            .Setup(e => e.X = 0xa0)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x8a, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0xa0, 0xa0, 0x00, 0x812, 2);
        emulator.AssertFlags(false, true, false, false);
    }
}
