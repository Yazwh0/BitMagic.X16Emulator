using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class EOR_Data0
{
    [TestMethod]
    public async Task Read_Data0_Abs_Step0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                eor DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.A = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xe1);

        Assert.AreEqual(0x00000, emulator.Vera.Data0_Address);
        Assert.AreEqual(0xee, emulator.Memory[0x9F23]);

        Assert.AreEqual(0x00, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Read_Data0_Abs_Step1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                eor DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 1;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.A = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xe1);

        Assert.AreEqual(0x00001, emulator.Vera.Data0_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F23]);

        Assert.AreEqual(0x01, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x10, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Read_Data0_AbsX_Step0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                eor $9f00, x
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.A = 0x0f;
                e.X = 0x23;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xe1);

        Assert.AreEqual(0x00000, emulator.Vera.Data0_Address);
        Assert.AreEqual(0xee, emulator.Memory[0x9F23]);

        Assert.AreEqual(0x00, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Read_Data0_AbsX_Step1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                eor $9f00, x
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 1;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.A = 0x0f;
                e.X = 0x23;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xe1);

        Assert.AreEqual(0x00001, emulator.Vera.Data0_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F23]);

        Assert.AreEqual(0x01, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x10, emulator.Memory[0x9F22]);
    }


    [TestMethod]
    public async Task Read_Data0_AbsY_Step0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                eor $9f00, y
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.A = 0x0f;
                e.Y = 0x23;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xe1);

        Assert.AreEqual(0x00000, emulator.Vera.Data0_Address);
        Assert.AreEqual(0xee, emulator.Memory[0x9F23]);

        Assert.AreEqual(0x00, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Read_Data0_AbsY_Step1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                eor $9f00, y
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 1;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.A = 0x0f;
                e.Y = 0x23;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xe1);

        Assert.AreEqual(0x00001, emulator.Vera.Data0_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F23]);

        Assert.AreEqual(0x01, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x10, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Read_Data0_Ind_Step0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                eor ($10)
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.Memory[0x10] = 0x23;
                e.Memory[0x11] = 0x9f;
                e.A = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xe1);

        Assert.AreEqual(0x00000, emulator.Vera.Data0_Address);
        Assert.AreEqual(0xee, emulator.Memory[0x9F23]);

        Assert.AreEqual(0x00, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Read_Data0_Ind_Step1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                eor ($10)
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 1;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.Memory[0x10] = 0x23;
                e.Memory[0x11] = 0x9f;
                e.A = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xe1);

        Assert.AreEqual(0x00001, emulator.Vera.Data0_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F23]);

        Assert.AreEqual(0x01, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x10, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Read_Data0_IndX_Step0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                eor ($0, x)
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.Memory[0x10] = 0x23;
                e.Memory[0x11] = 0x9f;
                e.A = 0x0f;
                e.X = 0x10;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xe1);

        Assert.AreEqual(0x00000, emulator.Vera.Data0_Address);
        Assert.AreEqual(0xee, emulator.Memory[0x9F23]);

        Assert.AreEqual(0x00, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Read_Data0_IndX_Step1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                eor ($0, x)
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 1;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.Memory[0x10] = 0x23;
                e.Memory[0x11] = 0x9f;
                e.A = 0x0f;
                e.X = 0x10;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xe1);

        Assert.AreEqual(0x00001, emulator.Vera.Data0_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F23]);

        Assert.AreEqual(0x01, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x10, emulator.Memory[0x9F22]);
    }


    [TestMethod]
    public async Task Read_Data0_IndY_Step0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                eor ($10), y
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.Memory[0x10] = 0x13;
                e.Memory[0x11] = 0x9f;
                e.A = 0x0f;
                e.Y = 0x10;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xe1);

        Assert.AreEqual(0x00000, emulator.Vera.Data0_Address);
        Assert.AreEqual(0xee, emulator.Memory[0x9F23]);

        Assert.AreEqual(0x00, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task Read_Data0_IndY_Step1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                eor ($10), y
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 1;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.Memory[0x10] = 0x13;
                e.Memory[0x11] = 0x9f;
                e.A = 0x0f;
                e.Y = 0x10;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(A: 0xe1);

        Assert.AreEqual(0x00001, emulator.Vera.Data0_Address);
        Assert.AreEqual(0xff, emulator.Memory[0x9F23]);

        Assert.AreEqual(0x01, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x10, emulator.Memory[0x9F22]);
    }
}