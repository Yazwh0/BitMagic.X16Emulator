using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class Interrupts
{
    [TestMethod]
    public async Task Interrupt_Hit()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                nop
                stp
                .org $900
                stp")
            .Setup(e =>
            {
                e.InterruptHit = InterruptSource.Vsync;
                e.InterruptMask = InterruptSource.Vsync;

                e.RomBank[0x3ffe] = 0x00;
                e.RomBank[0x3fff] = 0x09;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fb, [0x20, 0x10, 0x08]) // the flags and PC
            .Is(Registers.Sp, 0x1fa)
            .Flags(CpuFlags.InterruptDisable)
            .InterruptLines(irq: true)
            .StoppedAt(0x901)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Interrupt_Stack()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                nop
                stp
                .org $900
                stp")
            .Setup(e =>
            {
                e.InterruptHit = InterruptSource.Vsync;
                e.InterruptMask = InterruptSource.Vsync;

                e.RomBank[0x3ffe] = 0x00;
                e.RomBank[0x3fff] = 0x09;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x1fb, [0b00100000, 0x10, 0x08])
            .Is(Registers.Sp, 0x1fa) // 3 bytes
            .Flags(CpuFlags.InterruptDisable)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Interrupt_Stack_FlagsSet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                nop
                stp
                .org $900
                stp")
            .Setup(e =>
            {
                e.InterruptHit = InterruptSource.Vsync;
                e.InterruptMask = InterruptSource.Vsync;

                e.Carry = true;
                e.Zero = true;
                e.Decimal = true;
                e.Overflow = true;
                e.Negative = true;

                e.RomBank[0x3ffe] = 0x00;
                e.RomBank[0x3fff] = 0x09;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x1fb, 0b11101011) // no interrupt disable obv
            .Is(MemoryAreas.Ram, 0x1fc, [0x10, 0x08])
            .Is(Registers.Sp, 0x1fa) // 3 bytes
            .Flags(CpuFlags.Zero, CpuFlags.Negative, CpuFlags.Overflow, CpuFlags.Carry, CpuFlags.InterruptDisable)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Nmi_Hit()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                nop
                stp
                .org $900
                stp")
            .Setup(e =>
            {
                e.Nmi = true;

                e.RomBank[0x3ffa] = 0x00;
                e.RomBank[0x3ffb] = 0x09;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fb, [0x20, 0x10, 0x08]) // the flags and PC
            .Is(Registers.Sp, 0x1fa)
            .Flags(CpuFlags.InterruptDisable)
            .InterruptLines(nmi: true)
            .StoppedAt(0x901)
            .AssertNoOtherChangesExceptIo();
    }
}