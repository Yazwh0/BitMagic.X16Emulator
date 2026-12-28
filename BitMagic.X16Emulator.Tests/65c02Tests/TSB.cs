using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class TSB
{
    [TestMethod]
    public async Task Zp()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tsb $10
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x10] = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x04, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        Assert.AreEqual(0x03, emulator.Memory[0x10]);
        emulator.AssertState(0x02, 0x00, 0x00, 0x813, 5);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Zp_PreserveFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tsb $10
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x10] = 0x01;

                e.Carry = true;
                e.Negative = true;
                e.InterruptDisable = true;
                e.Overflow = true;
                e.Decimal = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertFlags(true, true, true, true, true, true);
    }

    [TestMethod]
    public async Task Zp_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tsb $10
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.Memory[0x10] = 0x00;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x00, emulator.Memory[0x10]);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Abs()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tsb $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x1234] = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x0c, emulator.Memory[0x810]);
        Assert.AreEqual(0x34, emulator.Memory[0x811]);
        Assert.AreEqual(0x12, emulator.Memory[0x812]);

        // emulation
        Assert.AreEqual(0x03, emulator.Memory[0x1234]);
        emulator.AssertState(0x02, 0x00, 0x00, 0x814, 6);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Abs_Readonly()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tsb $c000
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.RomBank[0x0000] = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x01, emulator.RomBank[0x0000]);
        emulator.AssertState(0x02, 0x00, 0x00, 0x814, 6);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Abs_PreserveFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tsb $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Memory[0x1234] = 0x03;

                e.Carry = true;
                e.Negative = true;
                e.InterruptDisable = true;
                e.Overflow = true;
                e.Decimal = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertFlags(false, true, true, true, true, true);
    }

    [TestMethod]
    public async Task Abs_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tsb $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.Memory[0x1234] = 0x00;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x00, emulator.Memory[0x1234]);
        emulator.AssertFlags(true, false, false, false);
    }
}