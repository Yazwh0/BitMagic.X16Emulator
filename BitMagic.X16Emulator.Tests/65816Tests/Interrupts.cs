using BitMagic.X16Emulator.Snapshot;

namespace BitMagic.X16Emulator.Tests.Opcodes65816;

// Each goes to its own address, with a stp there. In native mode the program bank goes on the stack too, first.
[TestClass]
public class Interrupts
{
    private const int CopHandler = 0x4000, BrkHandler = 0x4100, NmiHandler = 0x4200, IrqHandler = 0x4300;
    private const int EmulationCopHandler = 0x4400, EmulationNmiHandler = 0x4500, EmulationIrqHandler = 0x4600;

    private static void Vectors(Emulator emulator)
    {
        emulator.SetVector(0xffe4, CopHandler);
        emulator.SetVector(0xffe6, BrkHandler);
        emulator.SetVector(0xffea, NmiHandler);
        emulator.SetVector(0xffee, IrqHandler);
        emulator.SetVector(0xfff4, EmulationCopHandler);
        emulator.SetVector(0xfffa, EmulationNmiHandler);
        emulator.SetVector(0xfffe, EmulationIrqHandler); // brk as well

        for (var address = CopHandler; address <= EmulationIrqHandler; address += 0x100)
            emulator.Memory[address] = 0xdb;

        emulator.Brk_Causes_Stop = false;
    }

    // the byte after them is skipped. In emulation mode B is set, as there's one address for a brk and an IRQ.
    [TestMethod]
    [DataRow(0x00, "brk", Mode.Emulation, 0x1f0, EmulationIrqHandler, new byte[] { 0xb9, 0x12, 0x08 }, 7)]
    [DataRow(0x00, "brk", Mode.A8X8, 0x5000, BrkHandler, new byte[] { 0xb9, 0x12, 0x08, 0x34 }, 8)]
    [DataRow(0x00, "brk", Mode.A16X16, 0x5000, BrkHandler, new byte[] { 0x89, 0x12, 0x08, 0x34 }, 8)]
    [DataRow(0x02, "cop #$12", Mode.Emulation, 0x1f0, EmulationCopHandler, new byte[] { 0xb9, 0x12, 0x08 }, 7)]
    [DataRow(0x02, "cop #$12", Mode.A8X8, 0x5000, CopHandler, new byte[] { 0xb9, 0x12, 0x08, 0x34 }, 8)]
    [DataRow(0x02, "cop #$12", Mode.A16X16, 0x5000, CopHandler, new byte[] { 0x89, 0x12, 0x08, 0x34 }, 8)]
    public async Task Software(int opcode, string code, Mode mode, int sp, int handler, byte[] pushed, int cycles)
    {
        using var run = await Code816.Run(mode, code, cpu =>
        {
            (cpu.StackPointer, cpu.Pbr) = ((uint)sp, 0x34);
            cpu.SetFlags("NDC");
        }, Vectors, opcode);

        run.Compare()
            .Is(Registers.Sp, sp - pushed.Length)
            .Is(Registers.Pbr, 0)
            .Is(MemoryAreas.Ram, sp - pushed.Length + 1, pushed)
            .Flags("NIC") // decimal's cleared
            .StoppedAt(handler + 1, cycles)
            .AssertNoOtherChangesExceptIo();
    }

    // it's before the first instruction, so its address is what's pushed. B is clear in emulation mode.
    [TestMethod]
    [DataRow(false, Mode.Emulation, 0x1f0, EmulationIrqHandler, new byte[] { 0xa9, 0x10, 0x08 }, 7)]
    [DataRow(false, Mode.A8X8, 0x5000, IrqHandler, new byte[] { 0xb9, 0x10, 0x08, 0x34 }, 8)]
    [DataRow(false, Mode.A16X16, 0x5000, IrqHandler, new byte[] { 0x89, 0x10, 0x08, 0x34 }, 8)]
    [DataRow(true, Mode.Emulation, 0x1f0, EmulationNmiHandler, new byte[] { 0xa9, 0x10, 0x08 }, 7)]
    [DataRow(true, Mode.A8X8, 0x5000, NmiHandler, new byte[] { 0xb9, 0x10, 0x08, 0x34 }, 8)]
    [DataRow(true, Mode.A16X16, 0x5000, NmiHandler, new byte[] { 0x89, 0x10, 0x08, 0x34 }, 8)]
    public async Task Hardware(bool nmi, Mode mode, int sp, int handler, byte[] pushed, int cycles)
    {
        using var run = await Code816.Run(mode, "nop", cpu =>
        {
            (cpu.StackPointer, cpu.Pbr) = ((uint)sp, 0x34);
            cpu.SetFlags("NDC");
        }, e =>
        {
            Vectors(e);

            if (nmi)
                e.Nmi = true;
            else
                (e.InterruptHit, e.InterruptMask) = (InterruptSource.Vsync, InterruptSource.Vsync);
        });

        // the emulator has the instruction it's on as part of the interrupt's step, so only the CPU's own cycles are here
        run.Compare()
            .Is(Registers.Sp, sp - pushed.Length)
            .Is(Registers.Pbr, 0)
            .Is(MemoryAreas.Ram, sp - pushed.Length + 1, pushed)
            .Flags("NIC")
            .StoppedAt(handler + 1, cycles)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    [DataRow(Mode.Emulation)]
    [DataRow(Mode.A16X16)]
    public async Task Irq_Disabled(Mode mode)
    {
        using var run = await Code816.Run(mode, "nop", cpu => cpu.SetFlags("I"), e =>
        {
            Vectors(e);
            (e.InterruptHit, e.InterruptMask) = (InterruptSource.Vsync, InterruptSource.Vsync);
        });

        run.Compare()
            .Flags("I")
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    // and back again, with the sizes as they were
    [TestMethod]
    [DataRow(Mode.Emulation)]
    [DataRow(Mode.A8X8)]
    [DataRow(Mode.A16X16)]
    public async Task Rti_GoesBack(Mode mode)
    {
        using var run = await Code816.Run(mode, @"
                cop #$00
                stp
                .org $900
                rti", cpu => cpu.SetFlags("NC"), e =>
        {
            e.SetVector(0xffe4, 0x900);
            e.SetVector(0xfff4, 0x900);
        });

        run.Compare()
            .IgnoreStackHistory()
            .Flags("NC")
            .StoppedAt(0x813)
            .AssertNoOtherChangesExceptIo();
    }
}
