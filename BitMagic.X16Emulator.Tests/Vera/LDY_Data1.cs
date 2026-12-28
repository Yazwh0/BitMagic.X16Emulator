using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class LDY_Data1
{
    [TestMethod]
    public async Task Read_Data1_Step0()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            ldy DATA1
            stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 0;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(Y: 0xee);

        Assert.AreEqual(0x00000, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xee, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x00, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F22]);
    }


    [TestMethod]
    public async Task Read_Data1_Step1()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            ldy DATA1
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

        emulator.AssertState(Y: 0xee);

        Assert.AreEqual(0x00001, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x01, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x10, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Read_Data1_Step2()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            ldy DATA1
            stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 2;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0002] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(Y: 0xee);

        Assert.AreEqual(0x00002, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x02, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x20, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Read_Data1_Step3()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            ldy DATA1
            stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 4;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0004] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(Y: 0xee);

        Assert.AreEqual(0x00004, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x04, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x30, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Read_Data1_Step4()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            ldy DATA1
            stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 8;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0008] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(Y: 0xee);

        Assert.AreEqual(0x00008, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x08, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x40, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Read_Data1_Step5()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            ldy DATA1
            stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 16;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0010] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(Y: 0xee);

        Assert.AreEqual(0x00010, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x10, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x50, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Read_Data1_Step6()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            ldy DATA1
            stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 32;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0020] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(Y: 0xee);

        Assert.AreEqual(0x00020, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x20, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x60, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Read_Data1_Step7()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            ldy DATA1
            stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 64;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0040] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(Y: 0xee);

        Assert.AreEqual(0x00040, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x40, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x70, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Read_Data1_Step8()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            ldy DATA1
            stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 128;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0080] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(Y: 0xee);

        Assert.AreEqual(0x00080, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x80, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x80, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Read_Data1_Step9()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            ldy DATA1
            stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 256;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0100] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(Y: 0xee);

        Assert.AreEqual(0x00100, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x00, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x01, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x90, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Read_Data1_StepA()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            ldy DATA1
            stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 512;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0200] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(Y: 0xee);

        Assert.AreEqual(0x00200, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x00, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x02, emulator.Memory[0x9F21]);
        Assert.AreEqual(0xa0, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Read_Data1_StepB()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            ldy DATA1
            stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 40;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0028] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(Y: 0xee);

        Assert.AreEqual(0x00028, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x28, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0xb0, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Read_Data1_StepC()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            ldy DATA1
            stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 80;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0050] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(Y: 0xee);

        Assert.AreEqual(0x00050, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x50, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0xc0, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Read_Data1_StepD()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            ldy DATA1
            stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 160;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x00a0] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(Y: 0xee);

        Assert.AreEqual(0x000a0, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0xa0, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0xd0, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Read_Data1_StepE()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            ldy DATA1
            stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 320;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0140] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(Y: 0xee);

        Assert.AreEqual(0x00140, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x40, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x01, emulator.Memory[0x9F21]);
        Assert.AreEqual(0xe0, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Read_Data1_StepF()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            ldy DATA1
            stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 640;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0280] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(Y: 0xee);

        Assert.AreEqual(0x00280, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x80, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x02, emulator.Memory[0x9F21]);
        Assert.AreEqual(0xf0, emulator.Memory[0x9F22]);
    }
}

