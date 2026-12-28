using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class TSB_Data1
{
    [TestMethod]
    public async Task Abs_Step0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tsb DATA1
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Vera.Vram[0x0000] = 0x03;
                e.Vera.Data1_Step = 0;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x00000, emulator.Vera.Data1_Address);
        Assert.AreEqual(0x03, emulator.Vera.Vram[0x0000]);
        Assert.AreEqual(0x03, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x00, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Step0_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tsb DATA1
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.Vera.Vram[0x0000] = 0x00;
                e.Vera.Data1_Step = 0;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertFlags(Zero: true);
        Assert.AreEqual(0x00000, emulator.Vera.Data1_Address);
        Assert.AreEqual(0x00, emulator.Vera.Vram[0x0000]);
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
                tsb DATA1
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Vera.Vram[0x0000] = 0x01;
                e.Vera.Vram[0x0001] = 0xaa;
                e.Vera.Vram[0x0002] = 0xee;
                e.Vera.Vram[0x0003] = 0xff;
                e.Vera.Data1_Step = 1;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x00003, emulator.Vera.Data1_Address);
        Assert.AreEqual(0x01, emulator.Vera.Vram[0x0000]);
        Assert.AreEqual(0xaa, emulator.Vera.Vram[0x0001]);
        Assert.AreEqual(0x03, emulator.Vera.Vram[0x0002]);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x03, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x10, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Step1_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tsb DATA1
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.Vera.Vram[0x0000] = 0x00;
                e.Vera.Vram[0x0001] = 0xaa;
                e.Vera.Vram[0x0002] = 0xee;
                e.Vera.Vram[0x0003] = 0xff;
                e.Vera.Data1_Step = 1;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertFlags(Zero: true);
        Assert.AreEqual(0x00003, emulator.Vera.Data1_Address);
        Assert.AreEqual(0x00, emulator.Vera.Vram[0x0000]);
        Assert.AreEqual(0xaa, emulator.Vera.Vram[0x0001]);
        Assert.AreEqual(0x00, emulator.Vera.Vram[0x0002]);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x03, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x10, emulator.Memory[0x9F22]);
    }

}
