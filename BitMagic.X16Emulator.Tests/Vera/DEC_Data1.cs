using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class DEC_Data1
{
    [TestMethod]
    public async Task Abs_Step0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dec DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 0;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.AddrSel = true;
                e.Vera.Vram[0x0000] = 0x20;
                e.Vera.Vram[0x0001] = 0x30;
                e.Vera.Vram[0x0002] = 0x40;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x00000, emulator.Vera.Data1_Address);
        Assert.AreEqual(0x1f, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x00, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Step1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dec DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 1;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.AddrSel = true;
                e.Vera.Vram[0x0000] = 0x20;
                e.Vera.Vram[0x0001] = 0x30;
                e.Vera.Vram[0x0002] = 0x40;
                e.Vera.Vram[0x0003] = 0x50;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x00003, emulator.Vera.Data1_Address);
        Assert.AreEqual(0x20, emulator.Vera.Vram[0x0000]);
        Assert.AreEqual(0x30, emulator.Vera.Vram[0x0001]);
        Assert.AreEqual(0x1f, emulator.Vera.Vram[0x0002]);

        Assert.AreEqual(0x50, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x03, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x10, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task AbsX_Step0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dec $9f00, x
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 0;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.AddrSel = true;
                e.Vera.Vram[0x0000] = 0x20;
                e.Vera.Vram[0x0001] = 0x30;
                e.Vera.Vram[0x0002] = 0x40;
                e.X = 0x24;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x00000, emulator.Vera.Data1_Address);
        Assert.AreEqual(0x1f, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x00, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task AbsX_Step1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                dec $9f00, x
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 1;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.AddrSel = true;
                e.Vera.Vram[0x0000] = 0x20;
                e.Vera.Vram[0x0001] = 0x30;
                e.Vera.Vram[0x0002] = 0x40;
                e.Vera.Vram[0x0003] = 0x50;
                e.Vera.Vram[0x0004] = 0x60;
                e.X = 0x24;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x00004, emulator.Vera.Data1_Address);
        Assert.AreEqual(0x20, emulator.Vera.Vram[0x0000]);
        Assert.AreEqual(0x30, emulator.Vera.Vram[0x0001]);
        Assert.AreEqual(0x40, emulator.Vera.Vram[0x0002]);
        Assert.AreEqual(0x1f, emulator.Vera.Vram[0x0003]);

        Assert.AreEqual(0x60, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x04, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x10, emulator.Memory[0x9F22]);
    }

}