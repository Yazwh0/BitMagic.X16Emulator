using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Vera;

[TestClass]
public class Ien
{
    [TestMethod]
    public async Task Set_Vsync()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta IEN
                stp")
            .Setup(e => e.A = 0x01)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(true, emulator.Vera.Interrupt_VSync);
        Assert.AreEqual(false, emulator.Vera.Interrupt_Line);
        Assert.AreEqual(false, emulator.Vera.Interrupt_SpCol);
        Assert.AreEqual(false, emulator.Vera.Interrupt_AFlow);
        Assert.AreEqual(0x000, emulator.Vera.Interrupt_LineNum);

        Assert.AreEqual(0x01, emulator.Memory[0x9F26]);
    }

    [TestMethod]
    public async Task Set_Line()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta IEN
                stp")
            .Setup(e => e.A = 0x02)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(false, emulator.Vera.Interrupt_VSync);
        Assert.AreEqual(true, emulator.Vera.Interrupt_Line);
        Assert.AreEqual(false, emulator.Vera.Interrupt_SpCol);
        Assert.AreEqual(false, emulator.Vera.Interrupt_AFlow);
        Assert.AreEqual(0x000, emulator.Vera.Interrupt_LineNum);

        Assert.AreEqual(0x02, emulator.Memory[0x9F26]);
    }

    [TestMethod]
    public async Task Set_SpCol()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta IEN
                stp")
            .Setup(e => e.A = 0x04)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(false, emulator.Vera.Interrupt_VSync);
        Assert.AreEqual(false, emulator.Vera.Interrupt_Line);
        Assert.AreEqual(true, emulator.Vera.Interrupt_SpCol);
        Assert.AreEqual(false, emulator.Vera.Interrupt_AFlow);
        Assert.AreEqual(0x000, emulator.Vera.Interrupt_LineNum);

        Assert.AreEqual(0x04, emulator.Memory[0x9F26]);
    }

    [TestMethod]
    public async Task Set_AFlow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta IEN
                stp")
            .Setup(e =>
            {
                e.A = 0x08;
                e.InterruptDisable = true;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(false, emulator.Vera.Interrupt_VSync);
        Assert.AreEqual(false, emulator.Vera.Interrupt_Line);
        Assert.AreEqual(false, emulator.Vera.Interrupt_SpCol);
        Assert.AreEqual(true, emulator.Vera.Interrupt_AFlow);
        Assert.AreEqual(0x000, emulator.Vera.Interrupt_LineNum);

        Assert.AreEqual(0x08, emulator.Memory[0x9F26]);
    }

    [TestMethod]
    public async Task Set_HighLineBit()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta IEN
                stp")
            .Setup(e => e.A = 0x80)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(false, emulator.Vera.Interrupt_VSync);
        Assert.AreEqual(false, emulator.Vera.Interrupt_Line);
        Assert.AreEqual(false, emulator.Vera.Interrupt_SpCol);
        Assert.AreEqual(false, emulator.Vera.Interrupt_AFlow);
        Assert.AreEqual(0x100, emulator.Vera.Interrupt_LineNum);

        Assert.AreEqual(0x80, emulator.Memory[0x9F26]);
    }

    [TestMethod]
    public async Task Set_All()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta IEN
                stp")
            .Setup(e =>
            {
                e.A = 0xff;
                e.InterruptDisable = true;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(true, emulator.Vera.Interrupt_VSync);
        Assert.AreEqual(true, emulator.Vera.Interrupt_Line);
        Assert.AreEqual(true, emulator.Vera.Interrupt_SpCol);
        Assert.AreEqual(true, emulator.Vera.Interrupt_AFlow);
        Assert.AreEqual(0x100, emulator.Vera.Interrupt_LineNum);

        Assert.AreEqual(0x8f, emulator.Memory[0x9F26]);
    }

    [TestMethod]
    public async Task Set_IrqLine()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta IRQLINE_L
                stp")
            .Setup(e => e.A = 0xff)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x0ff, emulator.Vera.Interrupt_LineNum);

        Assert.AreEqual(0xff, emulator.Memory[0x9F28]);
    }

    [TestMethod]
    public async Task Set_IrqLineFull()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta IRQLINE_L
                stx IEN
                stp")
            .Setup(e =>
            {
                e.A = 0xff;
                e.X = 0x80;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x1ff, emulator.Vera.Interrupt_LineNum);

        Assert.AreEqual(0xff, emulator.Memory[0x9F28]);
    }
}