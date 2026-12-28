using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class PLA
{
    [TestMethod]
    public async Task Pla()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                pla
                stp")
            .Setup(e =>
            {
                e.Memory[0x1ff] = 0x20;
                e.StackPointer = 0x1fe; // one item on the stack
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x68)
            .Is(MemoryAreas.Ram, 0x1ff, 0x20)
            .Is(Registers.A, 0x20)
            .Is(Registers.Sp, 0x1ff)
            .Flags()
            .StoppedAt(0x812, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Pla_FromRom()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                jmp $c000")
            .Setup(e =>
            {
                e.Memory[0x1ff] = 0x20;
                e.StackPointer = 0x1fe; // one item on the stack

                e.RomBank[0x0000] = 0x68;
                e.RomBank[0x0001] = 0xdb;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x20)
            .Is(Registers.Sp, 0x1ff)
            .Flags()
            .StoppedAt(0xc002)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Pla_PreserveFlags()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                pla
                stp")
            .Setup(e =>
            {
                e.Memory[0x1ff] = 0x20;
                e.StackPointer = 0x1fe; // one item on the stack
                e.Carry = true;
                e.Decimal = true;
                e.InterruptDisable = true;
                e.Overflow = true;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x20)
            .Is(Registers.Sp, 0x1ff)
            .Flags(CpuFlags.Overflow, CpuFlags.Carry, CpuFlags.InterruptDisable, CpuFlags.Decimal)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Pla_Zero()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                pla
                stp")
            .Setup(e =>
            {
                e.Memory[0x1ff] = 0x00;
                e.StackPointer = 0x1fe; // one item on the stack
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x68)
            .Is(MemoryAreas.Ram, 0x1ff, 0x00)
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x1ff)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x812, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Pla_Negative()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                pla
                stp")
            .Setup(e =>
            {
                e.Memory[0x1ff] = 0xff;
                e.StackPointer = 0x1fe; // one item on the stack
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x68)
            .Is(MemoryAreas.Ram, 0x1ff, 0xff)
            .Is(Registers.A, 0xff)
            .Is(Registers.Sp, 0x1ff)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x812, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }
}