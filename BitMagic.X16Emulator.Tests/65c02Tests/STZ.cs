using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class STZ
{
    [TestMethod]
    public async Task ZeroPage()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                stz $10
                stp")
            .Setup(e => e.Memory[0x10] = 0xff)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x64, 0x10])
            .Is(MemoryAreas.Ram, 0x10, 0x00)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZeroPageX()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                stz $10, X
                stp")
            .Setup(e =>
            {
                e.X = 0x10;
                e.Memory[0x20] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x74, 0x10])
            .Is(MemoryAreas.Ram, 0x20, 0x00)
            .Is(Registers.A, 0x00)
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
                stz $a0, X
                stp")
            .Setup(e =>
            {
                e.X = 0x70;
                e.Memory[0x10] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x74, 0xa0])
            .Is(MemoryAreas.Ram, 0x10, 0x00)
            .Is(Registers.A, 0x00)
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
                stz $100
                stp")
            .Setup(e => e.Memory[0x100] = 0xff)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x9c, 0x00, 0x01])
            .Is(MemoryAreas.Ram, 0x100, 0x00)
            .Is(Registers.A, 0x00)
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
                stz $100, X
                stp")
            .Setup(e =>
            {
                e.X = 0x05;
                e.Memory[0x105] = 0xff;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x9e, 0x00, 0x01])
            .Is(MemoryAreas.Ram, 0x105, 0x00)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x814, cycles: 5)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ReadOnly_Abs()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stz $c000
                stp")
            .Setup(e => e.RomBank[0x0000] = 0x10)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x10, emulator.RomBank[0x0000]);
    }

    [TestMethod]
    public async Task ReadOnly_AbsX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stz $c000, x
                stp")
            .Setup(e =>
            {
                e.RomBank[0x0002] = 0x10;
                e.X = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x10, emulator.RomBank[0x0002]);
    }
}
