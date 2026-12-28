using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class LDA_Data1
{

    [TestMethod]
    public async Task Abs_Data1_Step0()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            lda DATA1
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

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x00000, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xee, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x00, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_Step1()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            lda DATA1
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

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x00001, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x01, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x10, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_Step2()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            lda DATA1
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

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x00002, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x02, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x20, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_Step3()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            lda DATA1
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

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x00004, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x04, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x30, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_Step4()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            lda DATA1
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

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x00008, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x08, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x40, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_Step5()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            lda DATA1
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

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x00010, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x10, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x50, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_Step6()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            lda DATA1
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

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x00020, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x20, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x60, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_Step7()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            lda DATA1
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

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x00040, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x40, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x70, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_Step8()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            lda DATA1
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

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x00080, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x80, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x80, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_Step9()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            lda DATA1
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

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x00100, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x00, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x01, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x90, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_StepA()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            lda DATA1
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

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x00200, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x00, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x02, emulator.Memory[0x9F21]);
        Assert.AreEqual(0xa0, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_StepB()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            lda DATA1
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

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x00028, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x28, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0xb0, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_StepC()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            lda DATA1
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

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x00050, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x50, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0xc0, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_StepD()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            lda DATA1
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

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x000a0, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0xa0, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0xd0, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_StepE()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            lda DATA1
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

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x00140, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x40, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x01, emulator.Memory[0x9F21]);
        Assert.AreEqual(0xe0, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_StepF()
    {
        using var run = await X16Test.Code(@"
            .machine CommanderX16R40
            .org $810
            lda DATA1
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

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x00280, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x80, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x02, emulator.Memory[0x9F21]);
        Assert.AreEqual(0xf0, emulator.Memory[0x9F22]);
    }


    [TestMethod]
    public async Task Abs_Data1_Step_Minus1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = -1;
                e.Vera.Data1_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0x01] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x1000 - 1, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0xff, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x0f, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x18, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_Step_Minus2()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = -2;
                e.Vera.Data1_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0x02] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x1000 - 2, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0xfe, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x0f, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x28, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_Step_Minus3()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = -4;
                e.Vera.Data1_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 4] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x1000 - 4, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0xfc, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x0f, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x38, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_Step_Minus4()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = -8;
                e.Vera.Data1_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0x08] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x1000 - 0x08, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0xf8, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x0f, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x48, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_Step_Minus5()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = -16;
                e.Vera.Data1_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0x10] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x1000 - 0x10, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0xf0, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x0f, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x58, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_Step_Minus6()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = -32;
                e.Vera.Data1_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0x20] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x1000 - 0x20, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0xe0, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x0f, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x68, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_Step_Minus7()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = -64;
                e.Vera.Data1_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0x40] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x1000 - 0x40, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0xc0, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x0f, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x78, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_Step_Minus8()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = -128;
                e.Vera.Data1_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0x80] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x1000 - 0x80, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x80, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x0f, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x88, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_Step_Minus9()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = -256;
                e.Vera.Data1_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0x100] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x1000 - 0x100, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x00, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x0f, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x98, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_Step_MinusA()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = -512;
                e.Vera.Data1_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0x200] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x1000 - 0x200, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x00, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x0e, emulator.Memory[0x9F21]);
        Assert.AreEqual(0xa8, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_Step_MinusB()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = -40;
                e.Vera.Data1_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0x28] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x1000 - 0x28, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0xd8, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x0f, emulator.Memory[0x9F21]);
        Assert.AreEqual(0xb8, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_Step_MinusC()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = -80;
                e.Vera.Data1_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0x50] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x1000 - 0x50, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0xb0, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x0f, emulator.Memory[0x9F21]);
        Assert.AreEqual(0xc8, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_Step_MinusD()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = -160;
                e.Vera.Data1_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0xa0] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x1000 - 0xa0, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x60, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x0f, emulator.Memory[0x9F21]);
        Assert.AreEqual(0xd8, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_Step_MinusE()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = -320;
                e.Vera.Data1_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0x140] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x1000 - 0x140, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0xc0, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x0e, emulator.Memory[0x9F21]);
        Assert.AreEqual(0xe8, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_Step_MinusF()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = -640;
                e.Vera.Data1_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0x280] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x1000 - 0x280, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x80, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x0d, emulator.Memory[0x9F21]);
        Assert.AreEqual(0xf8, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_Step_Wrap()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 1;
                e.Vera.Data1_Address = 0x1ffff;
                e.Vera.Vram[0x00000] = 0xff;
                e.Vera.Vram[0x1ffff] = 0xee;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x00000, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0x00, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x10, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Abs_Data1_Step_Minus_Wrap()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = -1;
                e.Vera.Data1_Address = 0x00000;
                e.Vera.Vram[0x00000] = 0xee;
                e.Vera.Vram[0x1ffff] = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xee);

        Assert.AreEqual(0x1ffff, emulator.Vera.Data1_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F24]);

        Assert.AreEqual(0xff, emulator.Memory[0x9F20]);
        Assert.AreEqual(0xff, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x19, emulator.Memory[0x9F22]);
    }
}