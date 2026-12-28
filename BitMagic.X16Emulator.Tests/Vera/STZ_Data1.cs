using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class STZ_Data1
{
    [TestMethod]
    public async Task Abs_Step0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stz DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 0;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0002] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x00000, emulator.Vera.Data1_Address);
        Assert.AreEqual(0x00, emulator.Memory[0x9F24]);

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
                stz DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 1;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x00001, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x00, emulator.Vera.Vram[0x0000]);
        Assert.AreEqual(0xff, emulator.Vera.Vram[0x0001]);

        Assert.AreEqual(0x01, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x10, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task AbsX_Step0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stz $9f00, x
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 0;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0002] = 0xff;
                e.X = 0x24;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x00000, emulator.Vera.Data1_Address);
        Assert.AreEqual(0x00, emulator.Memory[0x9F24]);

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
                stz $9f00, x
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 1;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.Vera.Vram[0x0002] = 0x11;
                e.X = 0x24;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x00002, emulator.Vera.Data1_Address);
        Assert.AreEqual(0x11, emulator.Memory[0x9F24]);

        Assert.AreEqual(0xee, emulator.Vera.Vram[0x0000]);
        Assert.AreEqual(0x00, emulator.Vera.Vram[0x0001]);

        Assert.AreEqual(0x02, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x10, emulator.Memory[0x9F22]);
    }
}