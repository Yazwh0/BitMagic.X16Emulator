using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class PLP
{
    [TestMethod]
    public async Task Plp_Carry()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                plp
                stp")
            .Setup(e =>
            {
                e.Memory[0x1ff] = 0x01 + 0x30;
                e.StackPointer = 0x1fe; // one item on the stack
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x28)
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x1ff)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x812, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Plp_Zero()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                plp
                stp")
            .Setup(e =>
            {
                e.Memory[0x1ff] = 0x02 + 0x30;
                e.StackPointer = 0x1fe; // one item on the stack
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x28)
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x1ff)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x812, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Plp_Interrupt()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                plp
                stp")
            .Setup(e =>
            {
                e.Memory[0x1ff] = 0x04 + 0x30;
                e.StackPointer = 0x1fe; // one item on the stack
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x28)
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x1ff)
            .Flags(CpuFlags.InterruptDisable)
            .StoppedAt(0x812, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Plp_Decimal ()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                plp
                stp")
            .Setup(e =>
            {
                e.Memory[0x1ff] = 0x08 + 0x30;
                e.StackPointer = 0x1fe; // one item on the stack
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x28)
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x1ff)
            .Flags(CpuFlags.Decimal)
            .StoppedAt(0x812, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Plp_Overflow()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                plp
                stp")
            .Setup(e =>
            {
                e.Memory[0x1ff] = 0x40 + 0x30;
                e.StackPointer = 0x1fe; // one item on the stack
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x28)
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x1ff)
            .Flags(CpuFlags.Overflow)
            .StoppedAt(0x812, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Plp_Negative()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                plp
                stp")
            .Setup(e =>
            {
                e.Memory[0x1ff] = 0x80 + 0x30;
                e.StackPointer = 0x1fe; // one item on the stack
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x28)
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x1ff)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x812, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Plp_All()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                plp
                stp")
            .Setup(e =>
            {
                e.Memory[0x1ff] = 0xff;
                e.StackPointer = 0x1fe; // one item on the stack
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x28)
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x1ff)
            .Flags(CpuFlags.Zero, CpuFlags.Negative, CpuFlags.Overflow, CpuFlags.Carry, CpuFlags.InterruptDisable, CpuFlags.Decimal)
            .StoppedAt(0x812, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }
}