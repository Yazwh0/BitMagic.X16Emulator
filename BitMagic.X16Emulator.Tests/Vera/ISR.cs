using BitMagic.Compiler;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Vera;

[TestClass]
public class Isr
{
    private const int AFLOW = 0x08;

    [TestMethod]
    public async Task Clear_Vsync()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta ISR
                stp")
            .Setup(e =>
            {
                e.Vera.Interrupt_Vsync_Hit = true;
                e.Memory[0x9F27] = 0x01;     // hit not yet set in init.

                e.A = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(AFLOW, emulator.Memory[0x9F27]);
        Assert.IsFalse(emulator.Vera.Interrupt_Vsync_Hit);
        Assert.IsFalse(emulator.Vera.Interrupt_Line_Hit);
        Assert.IsFalse(emulator.Vera.Interrupt_SpCol_Hit);
    }

    [TestMethod]
    public async Task Clear_Vsync_Preserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta ISR
                stp")
            .Setup(e =>
            {
                e.Vera.Interrupt_Vsync_Hit = true;
                e.Vera.Interrupt_Line_Hit = true;
                e.Vera.Interrupt_SpCol_Hit = true;
                e.Memory[0x9F27] = 0xff;     // hit not yet set in init.

                e.A = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0xfe, emulator.Memory[0x9F27]);
        Assert.IsFalse(emulator.Vera.Interrupt_Vsync_Hit);
        Assert.IsTrue(emulator.Vera.Interrupt_Line_Hit);
        Assert.IsTrue(emulator.Vera.Interrupt_SpCol_Hit);
    }

    [TestMethod]
    public async Task Clear_Line()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta ISR
                stp")
            .Setup(e =>
            {
                e.Vera.Interrupt_Line_Hit = true;
                e.Memory[0x9F27] = 0x02;     // hit not yet set in init.

                e.A = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(AFLOW, emulator.Memory[0x9F27]);
        Assert.IsFalse(emulator.Vera.Interrupt_Vsync_Hit);
        Assert.IsFalse(emulator.Vera.Interrupt_Line_Hit);
        Assert.IsFalse(emulator.Vera.Interrupt_SpCol_Hit);
    }

    [TestMethod]
    public async Task Clear_Line_Preserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta ISR
                stp")
            .Setup(e =>
            {
                e.Vera.Interrupt_Vsync_Hit = true;
                e.Vera.Interrupt_Line_Hit = true;
                e.Vera.Interrupt_SpCol_Hit = true;
                e.Memory[0x9F27] = 0xff;     // hit not yet set in init.

                e.A = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0xfd, emulator.Memory[0x9F27]);
        Assert.IsTrue(emulator.Vera.Interrupt_Vsync_Hit);
        Assert.IsFalse(emulator.Vera.Interrupt_Line_Hit);
        Assert.IsTrue(emulator.Vera.Interrupt_SpCol_Hit);
    }


    [TestMethod]
    public async Task Clear_Spcol()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta ISR
                stp")
            .Setup(e =>
            {
                e.Vera.Interrupt_SpCol_Hit = true;
                e.Memory[0x9F27] = 0x04;     // hit not yet set in init.

                e.A = 0x04;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(AFLOW, emulator.Memory[0x9F27]);
        Assert.IsFalse(emulator.Vera.Interrupt_Vsync_Hit);
        Assert.IsFalse(emulator.Vera.Interrupt_Line_Hit);
        Assert.IsFalse(emulator.Vera.Interrupt_SpCol_Hit);
    }

    [TestMethod]
    public async Task Clear_Spcol_Preserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta ISR
                stp")
            .Setup(e =>
            {
                e.Vera.Interrupt_Vsync_Hit = true;
                e.Vera.Interrupt_Line_Hit = true;
                e.Vera.Interrupt_SpCol_Hit = true;
                e.Memory[0x9F27] = 0xff;     // hit not yet set in init.

                e.A = 0x04;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0xfb, emulator.Memory[0x9F27]);
        Assert.IsTrue(emulator.Vera.Interrupt_Vsync_Hit);
        Assert.IsTrue(emulator.Vera.Interrupt_Line_Hit);
        Assert.IsFalse(emulator.Vera.Interrupt_SpCol_Hit);
    }

    [TestMethod]
    public async Task Clear_All()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta ISR
                stp")
            .Setup(e =>
            {
                e.Vera.Interrupt_Vsync_Hit = true;
                e.Vera.Interrupt_Line_Hit = true;
                e.Vera.Interrupt_SpCol_Hit = true;
                e.Memory[0x9F27] = 0xff;     // hit not yet set in init.

                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0xf8, emulator.Memory[0x9F27]);
        Assert.IsFalse(emulator.Vera.Interrupt_Vsync_Hit);
        Assert.IsFalse(emulator.Vera.Interrupt_Line_Hit);
        Assert.IsFalse(emulator.Vera.Interrupt_SpCol_Hit);
    }


    [TestMethod]
    public async Task Clear_All_NothingSet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta ISR
                stp")
            .Setup(e =>
            {
                e.Vera.Interrupt_Vsync_Hit = false;
                e.Vera.Interrupt_Line_Hit = false;
                e.Vera.Interrupt_SpCol_Hit = false;
                e.Memory[0x9F27] = 0x00;     // hit not yet set in init.

                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(AFLOW, emulator.Memory[0x9F27]);
        Assert.IsFalse(emulator.Vera.Interrupt_Vsync_Hit);
        Assert.IsFalse(emulator.Vera.Interrupt_Line_Hit);
        Assert.IsFalse(emulator.Vera.Interrupt_SpCol_Hit);
    }
}