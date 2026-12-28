using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class ORA_Data1
{
    [TestMethod]
    public async Task Abs_Step0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 0;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.A = 0x0f;
                e.Vera.AddrSel = true;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xef)
            .Data1(0x00000, step: 0, reads: 0xee)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Step1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora DATA1
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 1;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.A = 0x0f;
                e.Vera.AddrSel = true;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xef)
            .Data1(0x00001, step: 1, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_Step0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $9f00, x
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 0;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.A = 0x0f;
                e.X = 0x24;
                e.Vera.AddrSel = true;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xef)
            .Data1(0x00000, step: 0, reads: 0xee)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_Step1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $9f00, x
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 1;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.A = 0x0f;
                e.X = 0x24;
                e.Vera.AddrSel = true;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xef)
            .Data1(0x00001, step: 1, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }


    [TestMethod]
    public async Task AbsY_Step0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $9f00, y
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 0;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.A = 0x0f;
                e.Y = 0x24;
                e.Vera.AddrSel = true;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xef)
            .Data1(0x00000, step: 0, reads: 0xee)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsY_Step1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $9f00, y
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 1;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.A = 0x0f;
                e.Y = 0x24;
                e.Vera.AddrSel = true;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xef)
            .Data1(0x00001, step: 1, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Ind_Step0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($10)
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 0;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.Memory[0x10] = 0x24;
                e.Memory[0x11] = 0x9f;
                e.A = 0x0f;
                e.Vera.AddrSel = true;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xef)
            .Data1(0x00000, step: 0, reads: 0xee)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Ind_Step1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($10)
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 1;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.Memory[0x10] = 0x24;
                e.Memory[0x11] = 0x9f;
                e.A = 0x0f;
                e.Vera.AddrSel = true;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xef)
            .Data1(0x00001, step: 1, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndX_Step0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($0, x)
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 0;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.Memory[0x10] = 0x24;
                e.Memory[0x11] = 0x9f;
                e.A = 0x0f;
                e.X = 0x10;
                e.Vera.AddrSel = true;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xef)
            .Data1(0x00000, step: 0, reads: 0xee)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndX_Step1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($0, x)
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 1;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.Memory[0x10] = 0x24;
                e.Memory[0x11] = 0x9f;
                e.A = 0x0f;
                e.X = 0x10;
                e.Vera.AddrSel = true;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xef)
            .Data1(0x00001, step: 1, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }


    [TestMethod]
    public async Task IndY_Step0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($10), y
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 0;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.Memory[0x10] = 0x14;
                e.Memory[0x11] = 0x9f;
                e.A = 0x0f;
                e.Y = 0x10;
                e.Vera.AddrSel = true;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xef)
            .Data1(0x00000, step: 0, reads: 0xee)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndY_Step1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($10), y
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 1;
                e.Vera.Data1_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.Memory[0x10] = 0x14;
                e.Memory[0x11] = 0x9f;
                e.A = 0x0f;
                e.Y = 0x10;
                e.Vera.AddrSel = true;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xef)
            .Data1(0x00001, step: 1, reads: 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }
}