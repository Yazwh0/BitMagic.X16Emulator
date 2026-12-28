using BitMagic.X16Emulator.Snapshot;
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

        run.Compare()
            .Is(Registers.A, 0xe1)
            .Data0(0x00000, step: 0, reads: 0xee)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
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

        run.Compare()
            .Is(Registers.A, 0xe1)
            .Data0(0x00001, step: 1, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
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

        run.Compare()
            .Is(Registers.A, 0xe1)
            .Data0(0x00000, step: 0, reads: 0xee)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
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

        run.Compare()
            .Is(Registers.A, 0xe1)
            .Data0(0x00001, step: 1, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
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

        run.Compare()
            .Is(Registers.A, 0xe1)
            .Data0(0x00000, step: 0, reads: 0xee)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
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

        run.Compare()
            .Is(Registers.A, 0xe1)
            .Data0(0x00001, step: 1, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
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

        run.Compare()
            .Is(Registers.A, 0xe1)
            .Data0(0x00000, step: 0, reads: 0xee)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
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

        run.Compare()
            .Is(Registers.A, 0xe1)
            .Data0(0x00001, step: 1, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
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

        run.Compare()
            .Is(Registers.A, 0xe1)
            .Data0(0x00000, step: 0, reads: 0xee)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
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

        run.Compare()
            .Is(Registers.A, 0xe1)
            .Data0(0x00001, step: 1, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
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

        run.Compare()
            .Is(Registers.A, 0xe1)
            .Data0(0x00000, step: 0, reads: 0xee)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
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

        run.Compare()
            .Is(Registers.A, 0xe1)
            .Data0(0x00001, step: 1, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }
}