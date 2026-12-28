using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class TXS
{
    [TestMethod]
    public async Task Txs()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                txs
                stp")
            .Setup(e => e.X = 2)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x9a, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x02, 0x00, 0x812, 2, 0x102);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Txs_NoFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                txs
                stp")
            .Setup(e =>
            {
                e.X = 2;
                e.Zero = true;
                e.Negative = true;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x9a, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x02, 0x00, 0x812, 2, 0x102);
        emulator.AssertFlags(true, true, false, false);
    }
}