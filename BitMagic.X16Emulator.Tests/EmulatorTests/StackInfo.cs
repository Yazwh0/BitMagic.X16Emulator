using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Core;

[TestClass]
public class StackInfo
{
    [TestMethod]
    public async Task PHA_Normal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                pha
                stp")
            .Setup(e => e.A = 0xff)
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fd, 0xff)
            .Is(Registers.Sp, 0x1fc)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual((uint)0x810, emulator.StackInfo[253]);
    }

    [TestMethod]
    public async Task PHA_RamBank()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                pha
                stp")
            .Setup(e =>
            {
                e.A = 0xff;
                e.Memory[0x00] = 0x0a; // ram bank
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fd, 0xff)
            .Is(Registers.Sp, 0x1fc)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual((uint)0x000a0810, emulator.StackInfo[253]);
    }

    [TestMethod]
    public async Task PHA_RomBank()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                pha
                stp")
            .Setup(e =>
            {
                e.A = 0xff;
                e.Memory[0x01] = 0x0f; // rom bank
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fd, 0xff)
            .Is(Registers.Sp, 0x1fc)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual((uint)0x0f000810, emulator.StackInfo[253]);
    }

    [TestMethod]
    public async Task PHA_BothBank()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                pha
                stp")
            .Setup(e =>
            {
                e.A = 0xff;
                e.Memory[0x00] = 0x7f; // ram bank
                e.Memory[0x01] = 0x19; // rom bank
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fd, 0xff)
            .Is(Registers.Sp, 0x1fc)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual((uint)0x197f0810, emulator.StackInfo[253]);
    }

    [TestMethod]
    public async Task PHX_Normal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                phx
                stp")
            .Setup(e => e.X = 0xff)
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fd, 0xff)
            .Is(Registers.Sp, 0x1fc)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual((uint)0x810, emulator.StackInfo[253]);
    }

    [TestMethod]
    public async Task PHX_RamBank()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                phx
                stp")
            .Setup(e =>
            {
                e.A = 0xff;
                e.Memory[0x00] = 0x0a; // ram bank
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(Registers.Sp, 0x1fc)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual((uint)0x000a0810, emulator.StackInfo[253]);
    }

    [TestMethod]
    public async Task PHX_RomBank()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                phx
                stp")
            .Setup(e =>
            {
                e.X = 0xff;
                e.Memory[0x01] = 0x0f; // rom bank
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fd, 0xff)
            .Is(Registers.Sp, 0x1fc)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual((uint)0x0f000810, emulator.StackInfo[253]);
    }

    [TestMethod]
    public async Task PHX_BothBank()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                phx
                stp")
            .Setup(e =>
            {
                e.X = 0xff;
                e.Memory[0x00] = 0x7f; // ram bank
                e.Memory[0x01] = 0x19; // rom bank
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fd, 0xff)
            .Is(Registers.Sp, 0x1fc)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual((uint)0x197f0810, emulator.StackInfo[253]);
    }

    [TestMethod]
    public async Task PHY_Normal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                phy
                stp")
            .Setup(e => e.Y = 0xff)
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fd, 0xff)
            .Is(Registers.Sp, 0x1fc)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual((uint)0x810, emulator.StackInfo[253]);
    }

    [TestMethod]
    public async Task PHY_RamBank()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                phy
                stp")
            .Setup(e =>
            {
                e.Y = 0xff;
                e.Memory[0x00] = 0x0a; // ram bank
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fd, 0xff)
            .Is(Registers.Sp, 0x1fc)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual((uint)0x000a0810, emulator.StackInfo[253]);
    }

    [TestMethod]
    public async Task PHY_RomBank()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                phy
                stp")
            .Setup(e =>
            {
                e.Y = 0xff;
                e.Memory[0x01] = 0x0f; // rom bank
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fd, 0xff)
            .Is(Registers.Sp, 0x1fc)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual((uint)0x0f000810, emulator.StackInfo[253]);
    }

    [TestMethod]
    public async Task PHY_BothBank()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                phy
                stp")
            .Setup(e =>
            {
                e.Y = 0xff;
                e.Memory[0x00] = 0x7f; // ram bank
                e.Memory[0x01] = 0x19; // rom bank
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fd, 0xff)
            .Is(Registers.Sp, 0x1fc)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual((uint)0x197f0810, emulator.StackInfo[253]);
    }

    [TestMethod]
    public async Task PHP_Normal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                php
                stp")
            .Setup(e => e.Y = 0xff)
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fd, 0x30)
            .Is(Registers.Sp, 0x1fc)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual((uint)0x810, emulator.StackInfo[253]);
    }

    [TestMethod]
    public async Task PHP_RamBank()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                php
                stp")
            .Setup(e =>
            {
                e.Y = 0xff;
                e.Memory[0x00] = 0x0a; // ram bank
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fd, 0x30)
            .Is(Registers.Sp, 0x1fc)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual((uint)0x000a0810, emulator.StackInfo[253]);
    }

    [TestMethod]
    public async Task PHP_RomBank()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                php
                stp")
            .Setup(e =>
            {
                e.Y = 0xff;
                e.Memory[0x01] = 0x0f; // rom bank
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fd, 0x30)
            .Is(Registers.Sp, 0x1fc)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual((uint)0x0f000810, emulator.StackInfo[253]);
    }

    [TestMethod]
    public async Task PHP_BothBank()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                php
                stp")
            .Setup(e =>
            {
                e.Y = 0xff;
                e.Memory[0x00] = 0x7f; // ram bank
                e.Memory[0x01] = 0x19; // rom bank
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fd, 0x30)
            .Is(Registers.Sp, 0x1fc)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual((uint)0x197f0810, emulator.StackInfo[253]);
    }

    [TestMethod]
    public async Task JSR_Normal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jsr proc
                stp
            .proc:
                stp
                ")
            .Setup(e => e.Y = 0xff)
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fc, [0x12, 0x08]) // the return address
            .Is(Registers.Sp, 0x1fb)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual((uint)0x810, emulator.StackInfo[253]);
        Assert.AreEqual((uint)0x810, emulator.StackInfo[252]);
    }

    [TestMethod]
    public async Task JSR_RamBank()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jsr proc
                stp
            .proc:
                stp
                ")
            .Setup(e =>
            {
                e.Y = 0xff;
                e.Memory[0x00] = 0x0a; // ram bank
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fc, [0x12, 0x08]) // the return address
            .Is(Registers.Sp, 0x1fb)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual((uint)0x000a0810, emulator.StackInfo[253]);
        Assert.AreEqual((uint)0x000a0810, emulator.StackInfo[252]);
    }

    [TestMethod]
    public async Task JSR_RomBank()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jsr proc
                stp
            .proc:
                stp
                ")
            .Setup(e =>
            {
                e.Y = 0xff;
                e.Memory[0x01] = 0x0f; // rom bank
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fc, [0x12, 0x08]) // the return address
            .Is(Registers.Sp, 0x1fb)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual((uint)0x0f000810, emulator.StackInfo[253]);
        Assert.AreEqual((uint)0x0f000810, emulator.StackInfo[252]);
    }

    [TestMethod]
    public async Task JSR_BothBank()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jsr proc
                stp
            .proc:
                stp
                ")
            .Setup(e =>
            {
                e.Y = 0xff;
                e.Memory[0x00] = 0x7f; // ram bank
                e.Memory[0x01] = 0x19; // rom bank
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fc, [0x12, 0x08]) // the return address
            .Is(Registers.Sp, 0x1fb)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual((uint)0x197f0810, emulator.StackInfo[253]);
        Assert.AreEqual((uint)0x197f0810, emulator.StackInfo[252]);
    }

    [TestMethod]
    public async Task BRK_Normal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                brk
                stp
                .org $900
                stp
                ")
            .Setup(e =>
            {
                e.Nmi = false;

                e.RomBank[0x3ffe] = 0x00;
                e.RomBank[0x3fff] = 0x09;

                e.Brk_Causes_Stop = false;
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fb, [0x30, 0x12, 0x08]) // the flags and PC
            .Is(Registers.Sp, 0x1fa)
            .Flags(CpuFlags.InterruptDisable)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual((uint)0x810, emulator.StackInfo[253]);
        Assert.AreEqual((uint)0x810, emulator.StackInfo[252]);
        Assert.AreEqual((uint)0x810, emulator.StackInfo[251]);
    }

    [TestMethod]
    public async Task BRK_RamBank()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                brk
                stp
                .org $900
                stp
                ")
            .Setup(e =>
            {
                e.Memory[0x00] = 0x0a; // ram bank
                e.Nmi = false;

                e.RomBank[0x3ffe] = 0x00;
                e.RomBank[0x3fff] = 0x09;

                e.Brk_Causes_Stop = false;
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fb, [0x30, 0x12, 0x08]) // the flags and PC
            .Is(Registers.Sp, 0x1fa)
            .Flags(CpuFlags.InterruptDisable)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual((uint)0x000a0810, emulator.StackInfo[253]);
        Assert.AreEqual((uint)0x000a0810, emulator.StackInfo[252]);
        Assert.AreEqual((uint)0x000a0810, emulator.StackInfo[251]);
    }

    [TestMethod]
    public async Task BRK_RomBank()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                brk
                stp
                .org $900
                stp
                .org $a00
                stp
                ")
            .Setup(e =>
            {
                e.Memory[0x01] = 0x0f; // rom bank

                e.Nmi = false;

                e.RomBank[0x3ffe + 0x4000 * 0x0f] = 0x00;
                e.RomBank[0x3fff + 0x4000 * 0x0f] = 0x09;
                e.RomBank[0x3ffe] = 0x00;
                e.RomBank[0x3fff] = 0x0a;

                e.Brk_Causes_Stop = false;
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fb, [0x30, 0x12, 0x08]) // the flags and PC
            .Is(Registers.Sp, 0x1fa)
            .Flags(CpuFlags.InterruptDisable)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual((uint)0x0f000810, emulator.StackInfo[253]);
        Assert.AreEqual((uint)0x0f000810, emulator.StackInfo[252]);
        Assert.AreEqual((uint)0x0f000810, emulator.StackInfo[251]);
    }

    [TestMethod]
    public async Task BRK_BothBank()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                brk
                stp
                .org $900
                stp
                .org $a00
                stp
                ")
            .Setup(e =>
            {
                e.Memory[0x00] = 0x7f; // ram bank
                e.Memory[0x01] = 0x19; // rom bank

                e.Nmi = false;

                e.RomBank[0x3ffe + 0x4000 * 0x19] = 0x00;
                e.RomBank[0x3fff + 0x4000 * 0x19] = 0x09;
                e.RomBank[0x3ffe] = 0x00;
                e.RomBank[0x3fff] = 0x0a;

                e.Brk_Causes_Stop = false;
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fb, [0x30, 0x12, 0x08]) // the flags and PC
            .Is(Registers.Sp, 0x1fa)
            .Flags(CpuFlags.InterruptDisable)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual((uint)0x197f0810, emulator.StackInfo[253]);
        Assert.AreEqual((uint)0x197f0810, emulator.StackInfo[252]);
        Assert.AreEqual((uint)0x197f0810, emulator.StackInfo[251]);
    }
}