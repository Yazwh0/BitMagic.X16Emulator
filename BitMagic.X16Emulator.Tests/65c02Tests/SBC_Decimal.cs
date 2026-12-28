using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class SBC_Decimal
{
    [TestMethod]
    public async Task Imm()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc #$02
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Carry = true;
                e.Decimal = true;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xe9, emulator.Memory[0x810]);
        Assert.AreEqual(0x02, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x01, 0x00, 0x00, 0x813, 3);
        emulator.AssertFlags(false, false, false, true, false, true);
    }

    [TestMethod]
    public async Task Imm_ToZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc #$03
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Carry = true;
                e.Decimal = true;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xe9, emulator.Memory[0x810]);
        Assert.AreEqual(0x03, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x813, 3);
        emulator.AssertFlags(true, false, false, true, false, true);
    }

    [TestMethod]
    public async Task Imm_Overflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc #$04
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Carry = true;
                e.Decimal = true;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xe9, emulator.Memory[0x810]);
        Assert.AreEqual(0x04, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x99, 0x00, 0x00, 0x813, 3);
        emulator.AssertFlags(false, true, false, false, false, true);
    }
}