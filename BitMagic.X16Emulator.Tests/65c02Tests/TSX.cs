using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class TSX
{
    [TestMethod]
    public async Task Tsx_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tsx
                stp")
            .Setup(e =>
            {
                e.StackPointer = 0x1ff;
                e.X = 0x10;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xba, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0xff, 0x00, 0x812, 2, 0x1ff);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task Tsx_PreserveFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tsx
                stp")
            .Setup(e =>
            {
                e.StackPointer = 0x112;
                e.X = 0x10;
                e.Carry = true;
                e.Decimal = true;
                e.InterruptDisable = true;
                e.Overflow = true;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertFlags(false, false, true, true, true, true);
    }

    [TestMethod]
    public async Task Txs_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tsx
                stp")
            .Setup(e =>
            {
                e.StackPointer = 0x100;
                e.X = 0x10;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xba, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 2, 0x100);
        emulator.AssertFlags(true, false, false, false);
    }
}