using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class INX
{
    [TestMethod]
    public async Task Inx()
    {
        
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inx
                stp")
            .Setup(e => e.X = 2)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xe8, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x03, 0x00, 0x812, 2);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Inx_PreserveFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inx
                stp")
            .Setup(e =>
            {
                e.X = 2;
                e.InterruptDisable = true;
                e.Carry = true;
                e.Overflow = true;
                e.Decimal = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertFlags(false, false, true, true, true, true);
    }

    [TestMethod]
    public async Task Inx_ToZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inx
                stp")
            .Setup(e => e.X = 0xff)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xe8, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 2);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Inx_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inx
                stp")
            .Setup(e => e.X = 0xa0)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xe8, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0xa1, 0x00, 0x812, 2);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task Inx_ToNegative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                inx
                stp")
            .Setup(e => e.X = 0x7f)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xe8, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x80, 0x00, 0x812, 2);
        emulator.AssertFlags(false, true, false, false);
    }
}

