using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class LDA_Data0
{
    [TestMethod]
    public async Task Abs_Data0_Step0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x00000, step: 0, reads: 0xee)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_Step1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 1;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x00001, step: 1, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_Step2()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 2;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0002] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x00002, step: 2, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_Step3()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 4;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0004] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x00004, step: 4, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_Step4()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 8;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0008] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x00008, step: 8, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_Step5()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 16;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0010] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x00010, step: 16, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_Step6()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 32;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0020] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x00020, step: 32, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_Step7()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 64;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0040] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x00040, step: 64, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_Step8()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 128;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0080] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x00080, step: 128, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_Step9()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 256;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0100] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x00100, step: 256, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_StepA()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 512;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0200] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x00200, step: 512, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_StepB()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 40;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0028] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x00028, step: 40, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_StepC()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 80;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0050] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x00050, step: 80, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_StepD()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 160;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x00a0] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x000a0, step: 160, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_StepE()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 320;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0140] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x00140, step: 320, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_StepF()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 640;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0280] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x00280, step: 640, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_Step_Minus1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = -1;
                e.Vera.Data0_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0x01] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x1000 - 1, step: -1, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_Step_Minus2()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = -2;
                e.Vera.Data0_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0x02] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x1000 - 2, step: -2, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_Step_Minus3()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = -4;
                e.Vera.Data0_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 4] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x1000 - 4, step: -4, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_Step_Minus4()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = -8;
                e.Vera.Data0_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0x08] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x1000 - 0x08, step: -8, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_Step_Minus5()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = -16;
                e.Vera.Data0_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0x10] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x1000 - 0x10, step: -16, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_Step_Minus6()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = -32;
                e.Vera.Data0_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0x20] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x1000 - 0x20, step: -32, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_Step_Minus7()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = -64;
                e.Vera.Data0_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0x40] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x1000 - 0x40, step: -64, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_Step_Minus8()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = -128;
                e.Vera.Data0_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0x80] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x1000 - 0x80, step: -128, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_Step_Minus9()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = -256;
                e.Vera.Data0_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0x100] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x1000 - 0x100, step: -256, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_Step_MinusA()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = -512;
                e.Vera.Data0_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0x200] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x1000 - 0x200, step: -512, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_Step_MinusB()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = -40;
                e.Vera.Data0_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0x28] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x1000 - 0x28, step: -40, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_Step_MinusC()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = -80;
                e.Vera.Data0_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0x50] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x1000 - 0x50, step: -80, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_Step_MinusD()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = -160;
                e.Vera.Data0_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0xa0] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x1000 - 0xa0, step: -160, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_Step_MinusE()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = -320;
                e.Vera.Data0_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0x140] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x1000 - 0x140, step: -320, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_Step_MinusF()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = -640;
                e.Vera.Data0_Address = 0x1000;
                e.Vera.Vram[0x1000] = 0xee;
                e.Vera.Vram[0x1000 - 0x280] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x1000 - 0x280, step: -640, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_Step_Wrap()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 1;
                e.Vera.Data0_Address = 0x1ffff;
                e.Vera.Vram[0x00000] = 0xff;
                e.Vera.Vram[0x1ffff] = 0xee;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x00000, step: 1, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Data0_Step_Minus_Wrap()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = -1;
                e.Vera.Data0_Address = 0x00000;
                e.Vera.Vram[0x00000] = 0xee;
                e.Vera.Vram[0x1ffff] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xee)
            .Data0(0x1ffff, step: -1, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }
}