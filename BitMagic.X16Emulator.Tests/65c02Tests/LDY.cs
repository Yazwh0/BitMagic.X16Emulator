using BitMagic.X16Emulator.Snapshot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class LDY
{
    [TestMethod]
    public async Task Immediate()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                ldy #$44
                stp").Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xa0, 0x44])
            .Is(Registers.A, 0x00)
            .Is(Registers.Y, 0x44)
            .Flags()
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Immediate_PreserveFlags()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                ldy #$44
                stp")
            .Setup(e =>
            {
                e.Carry = true;
                e.Decimal = true;
                e.InterruptDisable = true;
                e.Overflow = true;
            })
            .Run();

        run.Compare()
            .Is(Registers.Y, 0x44)
            .Flags(CpuFlags.Overflow, CpuFlags.Carry, CpuFlags.InterruptDisable, CpuFlags.Decimal)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Immediate_ZeroFlag()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                ldy #$0
                stp").Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xa0, 0x00])
            .Is(Registers.A, 0x00)
            .Is(Registers.Y, 0x00)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Immediate_NegativeFlag()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                ldy #$ff
                stp").Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xa0, 0xff])
            .Is(Registers.A, 0x00)
            .Is(Registers.Y, 0xff)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZeroPage()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                ldy $10
                stp")
            .Setup(e => e.Memory[0x10] = 0x44)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xa4, 0x10])
            .Is(Registers.A, 0x00)
            .Is(Registers.Y, 0x44)
            .Flags()
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }


    [TestMethod]
    public async Task ZeroPage_PreserveFlags()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                ldy $10
                stp")
            .Setup(e =>
            {
                e.Memory[0x10] = 0x44;

                e.Carry = true;
                e.Decimal = true;
                e.InterruptDisable = true;
                e.Overflow = true;
            })
            .Run();

        run.Compare()
            .Is(Registers.Y, 0x44)
            .Flags(CpuFlags.Overflow, CpuFlags.Carry, CpuFlags.InterruptDisable, CpuFlags.Decimal)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZeroPageX()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                ldy $10, X
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0x44;
                e.X = 2;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xb4, 0x10])
            .Is(Registers.A, 0x00)
            .Is(Registers.Y, 0x44)
            .Flags()
            .StoppedAt(0x813, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZeroPageX_Wrap()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                ldy $a0, X
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0x44;
                e.X = 0x72;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xb4, 0xa0])
            .Is(Registers.A, 0x00)
            .Is(Registers.Y, 0x44)
            .Flags()
            .StoppedAt(0x813, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Absolute()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ldy $400
                stp")
            .Setup(e => e.Memory[0x400] = 0x44)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xac, 0x00, 0x04])
            .Is(Registers.A, 0x00)
            .Is(Registers.Y, 0x44)
            .Flags()
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsoluteX()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                ldy $400, X
                stp")
            .Setup(e =>
            {
                e.Memory[0x402] = 0x44;
                e.X = 2;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xbc, 0x00, 0x04])
            .Is(Registers.A, 0x00)
            .Is(Registers.Y, 0x44)
            .Flags()
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }
}
