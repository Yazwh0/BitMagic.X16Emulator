using BitMagic.X16Emulator.Snapshot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class LDX
{
    [TestMethod]
    public async Task Immediate()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                ldx #$44
                stp").Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xa2, 0x44])
            .Is(Registers.A, 0x00)
            .Is(Registers.X, 0x44)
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
                ldx #$44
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
            .Is(Registers.A, 0x00)
            .Is(Registers.X, 0x44)
            .Flags(CpuFlags.Overflow, CpuFlags.Carry, CpuFlags.InterruptDisable, CpuFlags.Decimal)
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Immediate_ZeroFlag()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                ldx #$0
                stp").Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xa2, 0x00])
            .Is(Registers.A, 0x00)
            .Is(Registers.X, 0x00)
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
                ldx #$ff
                stp").Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xa2, 0xff])
            .Is(Registers.A, 0x00)
            .Is(Registers.X, 0xff)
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
                ldx $10
                stp")
            .Setup(e => e.Memory[0x10] = 0x44)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xa6, 0x10])
            .Is(Registers.A, 0x00)
            .Is(Registers.X, 0x44)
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
                ldx $10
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
            .Is(Registers.A, 0x00)
            .Is(Registers.X, 0x44)
            .Flags(CpuFlags.Overflow, CpuFlags.Carry, CpuFlags.InterruptDisable, CpuFlags.Decimal)
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZeroPageY()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                ldx $10, Y
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0x44;
                e.Y = 2;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xb6, 0x10])
            .Is(Registers.A, 0x00)
            .Is(Registers.X, 0x44)
            .Flags()
            .StoppedAt(0x813, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZeroPageY_Wrap()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                ldx $a0, Y
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0x44;
                e.Y = 0x72;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xb6, 0xa0])
            .Is(Registers.A, 0x00)
            .Is(Registers.X, 0x44)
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
                ldx $400
                stp")
            .Setup(e => e.Memory[0x400] = 0x44)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xae, 0x00, 0x04])
            .Is(Registers.A, 0x00)
            .Is(Registers.X, 0x44)
            .Flags()
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task AbsoluteY()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                ldx $400, Y
                stp")
            .Setup(e =>
            {
                e.Memory[0x402] = 0x44;
                e.Y = 2;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xbe, 0x00, 0x04])
            .Is(Registers.A, 0x00)
            .Is(Registers.X, 0x44)
            .Flags()
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }
}
