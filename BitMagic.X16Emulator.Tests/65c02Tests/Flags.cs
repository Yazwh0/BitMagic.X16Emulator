using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class Flags
{
    [TestMethod]
    public async Task Sec()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sec
                stp").Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x38, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 2);
        emulator.AssertFlags(false, false, false, true);
    }

    [TestMethod]
    public async Task Clc()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                clc
                stp")
            .Setup(e => e.Carry = true)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x18, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 2);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Sed()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sed
                stp").Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xf8, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 2);
        emulator.AssertFlags(false, false, false, false, false, true);
    }

    [TestMethod]
    public async Task Cld()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cld
                stp")
            .Setup(e => e.Decimal = true)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xd8, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 2);
        emulator.AssertFlags(false, false, false, false, false, false);
    }

    [TestMethod]
    public async Task Sei()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sei
                stp").Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x78, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 2);
        emulator.AssertFlags(false, false, false, false, true, false);
    }

    [TestMethod]
    public async Task Cli()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cli
                stp")
            .Setup(e => e.InterruptDisable = true)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x58, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 2);
        emulator.AssertFlags(false, false, false, false, false, false);
    }

    [TestMethod]
    public async Task Clv()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                clv
                stp")
            .Setup(e => e.Overflow = true)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xb8, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 2);
        emulator.AssertFlags(false, false, false, false, false, false);
    }
}