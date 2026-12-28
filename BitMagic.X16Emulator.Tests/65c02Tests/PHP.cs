using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class PHP
{
    [TestMethod]
    public async Task Php_NoFlags()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                php
                stp").Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x08)
            .Is(MemoryAreas.Ram, 0x1fd, 0x30)
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x1fc)
            .Flags()
            .StoppedAt(0x812, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Php_Full()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                ldx #$ff
                txs
                lda #$ff
            .loop:
                php
                dec
                bne loop
                php
                stp").Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x100, 0x32)
            .Is(Registers.A, 0x00)
            .Is(Registers.X, 0xff)
            .Is(Registers.Sp, 0x1ff)
            .Flags(CpuFlags.Zero)
            .CanChange(MemoryAreas.Ram, 0x0101, 0x01ff)
            .AssertNoOtherChangesExceptIo();

        for (var i = 0x101; i < 0x180; i++)
            Assert.AreEqual(0x30, emulator.Memory[i]);
        for (var i = 0x180; i < 0x200; i++)
            Assert.AreEqual(0xb0, emulator.Memory[i]);
    }

    [TestMethod]
    public async Task Php_Carry()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                php
                stp")
            .Setup(e => e.Carry = true)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x1fd, 0x31)
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x1fc)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x812, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Php_Negative()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                php
                stp")
            .Setup(e => e.Negative = true)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x1fd, 0xb0)
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x1fc)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x812, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Php_Zero()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                php
                stp")
            .Setup(e => e.Zero = true)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x1fd, 0x32)
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x1fc)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x812, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Php_InterruptDisable()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                php
                stp")
            .Setup(e => e.InterruptDisable = true)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x1fd, 0x34)
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x1fc)
            .Flags(CpuFlags.InterruptDisable)
            .StoppedAt(0x812, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Php_Decimal()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                php
                stp")
            .Setup(e => e.Decimal = true)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x1fd, 0x38)
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x1fc)
            .Flags(CpuFlags.Decimal)
            .StoppedAt(0x812, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Php_Overflow()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                php
                stp")
            .Setup(e => e.Overflow = true)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x1fd, 0x70)
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x1fc)
            .Flags(CpuFlags.Overflow)
            .StoppedAt(0x812, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Php_All()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                php
                stp")
            .Setup(e =>
            {
                e.Zero = true;
                e.Negative = true;
                e.Carry= true;
                e.Decimal = true;
                e.InterruptDisable = true;
                e.Overflow = true;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x1fd, 0xff)
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x1fc)
            .Flags(CpuFlags.Zero, CpuFlags.Negative, CpuFlags.Overflow, CpuFlags.Carry, CpuFlags.InterruptDisable, CpuFlags.Decimal)
            .StoppedAt(0x812, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }
}

