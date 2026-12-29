using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class SBC
{
    [TestMethod]
    public async Task Imm()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc #$02
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Carry = true;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xe9, 0x02])
            .Is(Registers.A, 0x01)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_NoCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc #$02
                stp")
            .Setup(e =>
            {
                e.A = 0x04;
                e.Carry = false;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x01)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc #$03
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Carry = true;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_NoCarry_FromZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc #$00
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.Carry = false;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xff)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_Carry_FromZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc #$00
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.Carry = true;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_NegativeCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc #$03
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Carry = true;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xff)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_Overflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc #$20
                stp")
            .Setup(e =>
            {
                e.A = 0xa0;
                e.Carry = false;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x7f)
            .Flags(CpuFlags.Overflow, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Carry = true;
                e.Memory[0x1234] = 0x02;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xed, 0x34, 0x12])
            .Is(Registers.A, 0x01)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_NoCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x04;
                e.Carry = false;
                e.Memory[0x1234] = 0x02;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x01)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Carry = true;
                e.Memory[0x1234] = 0x03;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_NegativeCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Carry = true;
                e.Memory[0x1234] = 0x03;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xff)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Overflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc $1234
                stp")
            .Setup(e =>
            {
                e.A = 0xa0;
                e.Carry = false;
                e.Memory[0x1234] = 0x20;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x7f)
            .Flags(CpuFlags.Overflow, CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc $1230, x
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.X = 0x04;
                e.Carry = true;
                e.Memory[0x1234] = 0x02;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xfd, 0x30, 0x12])
            .Is(Registers.A, 0x01)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_PagePenatly()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc $11f0, x
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.X = 0x44;
                e.Carry = true;
                e.Memory[0x1234] = 0x02;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x01)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_NoCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc $1230, x
                stp")
            .Setup(e =>
            {
                e.A = 0x04;
                e.X = 0x04;
                e.Carry = false;
                e.Memory[0x1234] = 0x02;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x01)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc $1230, x
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.X = 0x04;
                e.Carry = true;
                e.Memory[0x1234] = 0x03;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_NegativeCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc $1230, x
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.X = 0x04;
                e.Carry = true;
                e.Memory[0x1234] = 0x03;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xff)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsX_Overflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc $1230, x
                stp")
            .Setup(e =>
            {
                e.A = 0xa0;
                e.X = 0x04;
                e.Carry = false;
                e.Memory[0x1234] = 0x20;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x7f)
            .Flags(CpuFlags.Overflow, CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Absy()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc $1230, y
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Y = 0x04;
                e.Carry = true;
                e.Memory[0x1234] = 0x02;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xf9, 0x30, 0x12])
            .Is(Registers.A, 0x01)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsY_PagePenatly()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc $11f0, y
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Y = 0x44;
                e.Carry = true;
                e.Memory[0x1234] = 0x02;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x01)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsY_NoCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc $1230, y
                stp")
            .Setup(e =>
            {
                e.A = 0x04;
                e.Y = 0x04;
                e.Carry = false;
                e.Memory[0x1234] = 0x02;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x01)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsY_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc $1230, y
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Y = 0x04;
                e.Carry = true;
                e.Memory[0x1234] = 0x03;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsY_NegativeCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc $1230, y
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Y = 0x04;
                e.Carry = true;
                e.Memory[0x1234] = 0x03;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xff)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsY_Overflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc $1230, y
                stp")
            .Setup(e =>
            {
                e.A = 0xa0;
                e.Y = 0x04;
                e.Carry = false;
                e.Memory[0x1234] = 0x20;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x7f)
            .Flags(CpuFlags.Overflow, CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc $12
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Carry = true;
                e.Memory[0x12] = 0x02;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xe5, 0x12])
            .Is(Registers.A, 0x01)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_NoCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc $12
                stp")
            .Setup(e =>
            {
                e.A = 0x04;
                e.Carry = false;
                e.Memory[0x12] = 0x02;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x01)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc $12
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Carry = true;
                e.Memory[0x12] = 0x03;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_NegativeCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc $12
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Carry = true;
                e.Memory[0x12] = 0x03;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xff)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_Overflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc $12
                stp")
            .Setup(e =>
            {
                e.A = 0xa0;
                e.Carry = false;
                e.Memory[0x12] = 0x20;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x7f)
            .Flags(CpuFlags.Overflow, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc $10,x
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Carry = true;
                e.Memory[0x12] = 0x02;
                e.X = 0x02;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xf5, 0x10])
            .Is(Registers.A, 0x01)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX_NoCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc $10,x
                stp")
            .Setup(e =>
            {
                e.A = 0x04;
                e.Carry = false;
                e.Memory[0x12] = 0x02;
                e.X = 0x02;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x01)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc $10,x
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Carry = true;
                e.Memory[0x12] = 0x03;
                e.X = 0x02;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX_NegativeCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc $10,x
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Carry = true;
                e.Memory[0x12] = 0x03;
                e.X = 0x02;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xff)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x813, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZpX_Overflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc $10,x
                stp")
            .Setup(e =>
            {
                e.A = 0xa0;
                e.Carry = false;
                e.Memory[0x12] = 0x20;
                e.X = 0x02;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x7f)
            .Flags(CpuFlags.Overflow, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndZp()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc ($12)
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Carry = true;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
                e.Memory[0x1234] = 0x02;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xF2, 0x12])
            .Is(Registers.A, 0x01)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndZp_NoCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc ($12)
                stp")
            .Setup(e =>
            {
                e.A = 0x04;
                e.Carry = false;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
                e.Memory[0x1234] = 0x02;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x01)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndZp_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc ($12)
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Carry = true;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
                e.Memory[0x1234] = 0x03;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndZp_NegativeCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc ($12)
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Carry = true;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
                e.Memory[0x1234] = 0x03;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xff)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndZp_Overflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc ($12)
                stp")
            .Setup(e =>
            {
                e.A = 0xa0;
                e.Carry = false;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
                e.Memory[0x1234] = 0x20;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x7f)
            .Flags(CpuFlags.Overflow, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndZpx()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc ($10, x)
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Carry = true;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
                e.Memory[0x1234] = 0x02;
                e.X = 0x02;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xe1, 0x10])
            .Is(Registers.A, 0x01)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndZpX_NoCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc ($10, x)
                stp")
            .Setup(e =>
            {
                e.A = 0x04;
                e.Carry = false;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
                e.Memory[0x1234] = 0x02;
                e.X = 0x02;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x01)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndZpX_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc ($10, x)
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Carry = true;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
                e.Memory[0x1234] = 0x03;
                e.X = 0x02;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndZpX_NegativeCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc ($10, x)
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Carry = true;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
                e.Memory[0x1234] = 0x03;
                e.X = 0x02;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xff)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndZpX_Overflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc ($10, x)
                stp")
            .Setup(e =>
            {
                e.A = 0xa0;
                e.Carry = false;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
                e.Memory[0x1234] = 0x20;
                e.X = 0x02;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x7f)
            .Flags(CpuFlags.Overflow, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndZpY()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc ($12), y
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Carry = true;
                e.Memory[0x12] = 0x30;
                e.Memory[0x13] = 0x12;
                e.Memory[0x1234] = 0x02;
                e.Y = 0x04;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xf1, 0x12])
            .Is(Registers.A, 0x01)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndZpY_PagePenatly()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc ($12), y
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Carry = true;
                e.Memory[0x12] = 0xf0;
                e.Memory[0x13] = 0x11;
                e.Memory[0x1234] = 0x02;
                e.Y = 0x44;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xf1, 0x12])
            .Is(Registers.A, 0x01)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 6)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndZpY_NoCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc ($12), y
                stp")
            .Setup(e =>
            {
                e.A = 0x04;
                e.Carry = false;
                e.Memory[0x12] = 0x30;
                e.Memory[0x13] = 0x12;
                e.Memory[0x1234] = 0x02;
                e.Y = 0x04;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x01)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndZpY_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc ($12), y
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Carry = true;
                e.Memory[0x12] = 0x30;
                e.Memory[0x13] = 0x12;
                e.Memory[0x1234] = 0x03;
                e.Y = 0x04;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndZpY_NegativeCarry()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc ($12), y
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Carry = true;
                e.Memory[0x12] = 0x30;
                e.Memory[0x13] = 0x12;
                e.Memory[0x1234] = 0x03;
                e.Y = 0x04;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xff)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task IndZpY_Overflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc ($12), y
                stp")
            .Setup(e =>
            {
                e.A = 0xa0;
                e.Carry = false;
                e.Memory[0x12] = 0x30;
                e.Memory[0x13] = 0x12;
                e.Memory[0x1234] = 0x20;
                e.Y = 0x04;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x7f)
            .Flags(CpuFlags.Overflow, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }
}