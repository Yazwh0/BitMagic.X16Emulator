using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class ORA
{
    [TestMethod]
    public async Task Imm()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora #$03
                stp")
            .Setup(e => e.A = 0x2)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x09, 0x03])
            .Is(Registers.A, 0x03)
            .Flags()
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora #$00
                stp")
            .Setup(e => e.A = 0x00)
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora #0b10000000
                stp")
            .Setup(e => e.A = 0b00000001)
            .Run();

        run.Compare()
            .Is(Registers.A, 0b10000001)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_CarryPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora #0b10000001
                stp")
            .Setup(e =>
            {
                e.A = 0b10000000;
                e.Carry = true;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0b10000001)
            .Flags(CpuFlags.Negative, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x2;
                e.Memory[0x1234] = 0x03;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x0d, 0x34, 0x12])
            .Is(Registers.A, 0x03)
            .Flags()
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.Memory[0x1234] = 0x00;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $1234
                stp")
            .Setup(e =>
            {
                e.A = 0b10000000;
                e.Memory[0x1234] = 0b00000001;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0b10000001)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }


    [TestMethod]
    public async Task Abs_CarryPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $1234
                stp")
            .Setup(e =>
            {
                e.A = 0b10000000;
                e.Carry = true;
                e.Memory[0x1234] = 0b00000000;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0b10000000)
            .Flags(CpuFlags.Negative, CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $1200,x
                stp")
            .Setup(e =>
            {
                e.A = 0x2;
                e.Memory[0x1234] = 0x03;
                e.X = 0x34;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x1d, 0x00, 0x12])
            .Is(Registers.A, 0x03)
            .Flags()
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $1200,x
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.Memory[0x1234] = 0x00;
                e.X = 0x34;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $1200,x
                stp")
            .Setup(e =>
            {
                e.A = 0b10000000;
                e.Memory[0x1234] = 0b00000001;
                e.X = 0x34;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0b10000001)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }


    [TestMethod]
    public async Task AbsX_CarryPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $1200,x
                stp")
            .Setup(e =>
            {
                e.A = 0b10000001;
                e.Carry = true;
                e.Memory[0x1234] = 0b00000001;
                e.X = 0x34;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0b10000001)
            .Flags(CpuFlags.Negative, CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_PagePenatly()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $12a0,x
                stp")
            .Setup(e =>
            {
                e.A = 0x2;
                e.Memory[0x1310] = 0x03;
                e.X = 0x70;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x03)
            .Flags()
            .StoppedAt(0x814, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsY()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $1200,y
                stp")
            .Setup(e =>
            {
                e.A = 0x2;
                e.Memory[0x1234] = 0x03;
                e.Y = 0x34;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x19, 0x00, 0x12])
            .Is(Registers.A, 0x03)
            .Flags()
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsY_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $1200,y
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.Memory[0x1234] = 0x00;
                e.Y = 0x34;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsY_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $1200,y
                stp")
            .Setup(e =>
            {
                e.A = 0b10000010;
                e.Memory[0x1234] = 0b00000010;
                e.Y = 0x34;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0b10000010)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsY_CarryPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $1200,y
                stp")
            .Setup(e =>
            {
                e.A = 0b10000001;
                e.Carry = true;
                e.Memory[0x1234] = 0b00000001;
                e.Y = 0x34;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0b10000001)
            .Flags(CpuFlags.Negative, CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsY_PagePenatly()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $12a0,y
                stp")
            .Setup(e =>
            {
                e.A = 0x2;
                e.Memory[0x1310] = 0x03;
                e.Y = 0x70;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x03)
            .Flags()
            .StoppedAt(0x814, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $12
                stp")
            .Setup(e =>
            {
                e.A = 0x2;
                e.Memory[0x12] = 0x03;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x05, 0x12])
            .Is(Registers.A, 0x03)
            .Flags()
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $12
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.Memory[0x12] = 0x00;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $12
                stp")
            .Setup(e =>
            {
                e.A = 0b10000001;
                e.Memory[0x12] = 0b00000001;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0b10000001)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_CarryPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $12
                stp")
            .Setup(e =>
            {
                e.A = 0b10000001;
                e.Carry = true;
                e.Memory[0x12] = 0b00000001;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0b10000001)
            .Flags(CpuFlags.Negative, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $10,x
                stp")
            .Setup(e =>
            {
                e.A = 0x2;
                e.Memory[0x12] = 0x03;
                e.X = 0x02;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x15, 0x10])
            .Is(Registers.A, 0x03)
            .Flags()
            .StoppedAt(0x813, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $10,x
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.Memory[0x12] = 0x00;
                e.X = 0x02;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x813, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $10,x
                stp")
            .Setup(e =>
            {
                e.A = 0b10000001;
                e.Memory[0x12] = 0b00000001;
                e.X = 0x02;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0b10000001)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x813, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX_CarryPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $10,x
                stp")
            .Setup(e =>
            {
                e.A = 0b10000001;
                e.Carry = true;
                e.Memory[0x12] = 0b00000001;
                e.X = 0x02;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0b10000001)
            .Flags(CpuFlags.Negative, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndZp()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($12)
                stp")
            .Setup(e =>
            {
                e.A = 0x2;
                e.Memory[0x1234] = 0x03;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x12, 0x12])
            .Is(Registers.A, 0x03)
            .Flags()
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndZp_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($12)
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.Memory[0x1234] = 0x00;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndZp_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($12)
                stp")
            .Setup(e =>
            {
                e.A = 0b10000001;
                e.Memory[0x1234] = 0b00000001;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0b10000001)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndZp_CarryPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($12)
                stp")
            .Setup(e =>
            {
                e.A = 0b10000001;
                e.Carry = true;
                e.Memory[0x1234] = 0b00000001;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0b10000001)
            .Flags(CpuFlags.Negative, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($10,x)
                stp")
            .Setup(e =>
            {
                e.A = 0x2;
                e.Memory[0x1234] = 0x03;
                e.X = 0x02;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x01, 0x10])
            .Is(Registers.A, 0x03)
            .Flags()
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndX_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($10,x)
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.Memory[0x1234] = 0x00;
                e.X = 0x02;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndX_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($10,x)
                stp")
            .Setup(e =>
            {
                e.A = 0b10000001;
                e.Memory[0x1234] = 0b00000001;
                e.X = 0x02;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0b10000001)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndX_CarryPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($10,x)
                stp")
            .Setup(e =>
            {
                e.A = 0b10000001;
                e.Carry = true;
                e.Memory[0x1234] = 0b00000001;
                e.X = 0x02;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0b10000001)
            .Flags(CpuFlags.Negative, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndY()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($10),y
                stp")
            .Setup(e =>
            {
                e.A = 0x2;
                e.Memory[0x1234] = 0x03;
                e.Y = 0x34;
                e.Memory[0x10] = 0x00;
                e.Memory[0x11] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x11, 0x10])
            .Is(Registers.A, 0x03)
            .Flags()
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndY_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($10),y
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.Memory[0x1234] = 0x00;
                e.Y = 0x34;
                e.Memory[0x10] = 0x00;
                e.Memory[0x11] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndY_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($10),y
                stp")
            .Setup(e =>
            {
                e.A = 0b10000001;
                e.Memory[0x1234] = 0b00000001;
                e.Y = 0x34;
                e.Memory[0x10] = 0x00;
                e.Memory[0x11] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0b10000001)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndY_CarryPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($10),y
                stp")
            .Setup(e =>
            {
                e.A = 0b10000001;
                e.Carry = true;
                e.Memory[0x1234] = 0b00000001;
                e.Y = 0x34;
                e.Memory[0x10] = 0x00;
                e.Memory[0x11] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0b10000001)
            .Flags(CpuFlags.Negative, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndY_PagePenatly()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($10),y
                stp")
            .Setup(e =>
            {
                e.A = 0x2;
                e.Memory[0x1310] = 0x03;
                e.Y = 0x70;
                e.Memory[0x10] = 0xa0;
                e.Memory[0x11] = 0x12;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x03)
            .Flags()
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }
}