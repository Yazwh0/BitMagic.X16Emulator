using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Core;

[TestClass]
public class EmulatorTests
{
    [TestMethod]
    public void SetMemory()
    {
        using var emulator = new Emulator();

        emulator.Memory[0x810] = 0xdb;

        Assert.AreEqual(0xdb, emulator.Memory[0x810]);
    }

    [TestMethod]
    public async Task CarryFlag()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Carry = true)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xdb)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Carry)
            .InterruptLines()
            .StoppedAt(0x811, cycles: 0)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task ZeroFlag()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Zero = true)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xdb)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero)
            .InterruptLines()
            .StoppedAt(0x811, cycles: 0)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task NegativeFlag()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Negative = true)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xdb)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Negative)
            .InterruptLines()
            .StoppedAt(0x811, cycles: 0)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task OverflowFlag()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Overflow = true)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xdb)
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Overflow)
            .InterruptLines()
            .StoppedAt(0x811, cycles: 0)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Interrupt_Set()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                .org $900
                stp")
            .Setup(e =>
            {
                e.InterruptHit = InterruptSource.Vsync;
                e.InterruptMask = InterruptSource.Vsync;

                // set interrupt vector to $900
                e.RomBank[0x3ffe] = 0x00;
                e.RomBank[0x3fff] = 0x09;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fb, [0x20, 0x10, 0x08]) // the flags and PC
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x1fd - 3)
            .Flags(CpuFlags.InterruptDisable)
            .InterruptLines(irq: true)
            .StoppedAt(0x901, cycles: 7)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Interrupt_ClearDecimal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                .org $900
                stp")
            .Setup(e =>
            {
                e.InterruptHit = InterruptSource.Vsync;
                e.InterruptMask = InterruptSource.Vsync;
                e.Decimal = true;

                // set interrupt vector to $900
                e.RomBank[0x3ffe] = 0x00;
                e.RomBank[0x3fff] = 0x09;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fb, [0x28, 0x10, 0x08]) // the flags and PC
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x1fd - 3)
            .Flags(CpuFlags.InterruptDisable)
            .InterruptLines(irq: true)
            .StoppedAt(0x901, cycles: 7)
            .AssertNoOtherChangesExceptIo();
    }


    [TestMethod]
    public async Task Interrupt_Notset()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                // nothing pending, so no interrupt is taken
                e.InterruptHit = InterruptSource.None;
                e.InterruptMask = InterruptSource.Vsync;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xdb)
            .Is(Registers.A, 0x00)
            .Flags()
            .InterruptLines()
            .StoppedAt(0x811, cycles: 0)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Interrupt_Set_RomChange()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                .org $900
                stp
                .org $a00
                stp")
            .Setup(e =>
            {
                e.InterruptHit = InterruptSource.Vsync;
                e.InterruptMask = InterruptSource.Vsync;

                // always uses rom bank 0 for interrupts

                e.RomBank[0x4000 * 5 + 0x3ffe] = 0x00;
                e.RomBank[0x4000 * 5 + 0x3fff] = 0x09;
                e.RomBank[0x4000 * 0 + 0x3ffe] = 0x00;
                e.RomBank[0x4000 * 0 + 0x3fff] = 0x0a;
                e.Memory[0x01] = 0x05;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fb, [0x20, 0x10, 0x08]) // the flags and PC
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x1fd - 3)
            .Flags(CpuFlags.InterruptDisable)
            .InterruptLines(irq: true)
            .StoppedAt(0xa01)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Nmi_Precidence()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                .org $900
                stp
                .org $a00
                stp
                ")
            .Setup(e =>
            {
                e.Nmi = true;
                e.InterruptHit = InterruptSource.Vsync;
                e.InterruptMask = InterruptSource.Vsync;

                // set interrupt vector to $900
                e.RomBank[0x3ffa] = 0x00;
                e.RomBank[0x3ffb] = 0x09;
                e.RomBank[0x3ffe] = 0x00;
                e.RomBank[0x3fff] = 0x0a;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fb, [0x20, 0x10, 0x08]) // the flags and PC
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x1fd - 3)
            .Flags(CpuFlags.InterruptDisable)
            .InterruptLines(irq: true, nmi: true)
            .StoppedAt(0x901, cycles: 7)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Nmi_Set()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                .org $900
                stp")
            .Setup(e =>
            {
                e.Nmi = true;

                // set interrupt vector to $900
                e.RomBank[0x3ffa] = 0x00;
                e.RomBank[0x3ffb] = 0x09;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fb, [0x20, 0x10, 0x08]) // the flags and PC
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x1fd - 3)
            .Flags(CpuFlags.InterruptDisable) // nmi doesn't get cleared
            .InterruptLines(nmi: true)
            .StoppedAt(0x901, cycles: 7)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Nmi_Set_IgnoreInterruptDisable()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                .org $900
                stp")
            .Setup(e =>
            {
                e.Nmi = true;
                e.InterruptDisable = true;

                // set interrupt vector to $900
                e.RomBank[0x3ffa] = 0x00;
                e.RomBank[0x3ffb] = 0x09;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fb, [0x24, 0x10, 0x08]) // the flags and PC
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x1fd - 3)
            .Flags(CpuFlags.InterruptDisable) // nmi doesn't get cleared
            .InterruptLines(nmi: true)
            .StoppedAt(0x901, cycles: 7)
            .AssertNoOtherChangesExceptIo();
    }

    // Cant test as VIA clears NMI when it checks
    [TestMethod]
    public async Task Nmi_Notset()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Nmi = false)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xdb)
            .Is(Registers.A, 0x00)
            .Flags()
            .InterruptLines()
            .StoppedAt(0x811, cycles: 0)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Nmi_Set_RomChange()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                .org $900
                stp
                .org $a00
                stp")
            .Setup(e =>
            {
                e.Nmi = true;

                e.RomBank[0x4000 * 0 + 0x3ffa] = 0x00;
                e.RomBank[0x4000 * 0 + 0x3ffb] = 0x0a;
                e.RomBank[0x4000 * 5 + 0x3ffa] = 0x00;
                e.RomBank[0x4000 * 5 + 0x3ffb] = 0x09;
                e.Memory[0x01] = 0x05;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fb, [0x20, 0x10, 0x08]) // the flags and PC
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x1fd - 3)
            .Flags(CpuFlags.InterruptDisable)
            .InterruptLines(nmi: true)
            .StoppedAt(0xa01)
            .AssertNoOtherChangesExceptIo();
    }

    // Cant test as VIA clears NMI when it checks
    [TestMethod]
    public async Task Memory_Bank_Init()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810                
                stp")
            .Setup(e =>
            {
                e.RamBank[0x2000] = 0x02;
                e.RamBank[0x2000 + 0x1fff] = 0x04;
                e.Memory[0x00] = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x02, emulator.Memory[0xa000]);
        Assert.AreEqual(0x04, emulator.Memory[0xa000 + 0x1fff]);
    }
}