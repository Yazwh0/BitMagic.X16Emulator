using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Vera;

[TestClass]
public class Ctrl
{
    [TestMethod]
    public async Task Set_Addr()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta CTRL
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x11111;
                e.Vera.Data1_Address = 0x12222;
                e.A = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(true, emulator.Vera.AddrSel);
        Assert.AreEqual(0x01, emulator.Memory[0x9F25]);

        Assert.AreEqual(0x22, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x22, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x01, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task UnSet_Addr()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta CTRL
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x11111;
                e.Vera.Data1_Address = 0x12222;
                e.Vera.AddrSel = false;
                e.A = 0x00;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(false, emulator.Vera.AddrSel);
        Assert.AreEqual(0x00, emulator.Memory[0x9F25]);

        Assert.AreEqual(0x11, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x11, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x01, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Set_All()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta CTRL
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x11111;
                e.Vera.Data1_Address = 0x12222;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        // bit 7 resets VERA (Reset.cs), so it's off the bus and CTRL reads 0
        Assert.IsTrue(emulator.Vera.Resetting);
        Assert.AreEqual(0x00, emulator.Memory[0x9F25]);
    }
}