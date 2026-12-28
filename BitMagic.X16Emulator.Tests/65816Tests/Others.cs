using BitMagic.X16Emulator.Snapshot;

namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class Others
{
    // wdm is WDC's for one day, and does nothing with its byte until then
    [TestMethod]
    [DataRow(0xea, "nop", 1)]
    [DataRow(0x42, "wdm #$db", 2)]
    public async Task DoesNothing(int opcode, string code, int length)
    {
        foreach (var mode in Enum.GetValues<Mode>())
        {
            using var run = await Code816.Run(mode, code, cpu => cpu.SetFlags("NVZC"), opcode: opcode);

            run.Compare()
                .Flags("NVZC")
                .StoppedAt(0x811 + length, cycles: 2)
                .AssertNoOtherChangesExceptIo();
        }
    }

    [TestMethod]
    [DataRow(0xdb)]
    public async Task Stp(int opcode)
    {
        foreach (var mode in Enum.GetValues<Mode>())
        {
            using var run = await Code816.Run(mode, "", opcode: opcode);

            run.Compare()
                .Flags("")
                .StoppedAt(0x811, cycles: 0)
                .AssertNoOtherChangesExceptIo();
        }
    }

    // with interrupts off it carries on after the wai
    [TestMethod]
    [DataRow(0xcb)]
    public async Task Wai_InterruptsDisabled(int opcode)
    {
        foreach (var mode in Enum.GetValues<Mode>())
        {
            using var run = await Code816.Run(mode, "wai\nldx #1", cpu => cpu.SetFlags("I"), e =>
            {
                e.InterruptMask = InterruptSource.Vsync;
                e.Memory[0x9f26] = 0x01;
            }, opcode);

            run.Compare()
                .Is(Registers.X, 1)
                .Flags("I")
                .StoppedAt(mode.X16() ? 0x815 : 0x814)
                .AssertNoOtherChangesExceptIo();

            Assert.IsTrue(run.Emulator.Clock > 0x1000, "It didn't wait.");
        }
    }

    // and with them on it's after the interrupt
    [TestMethod]
    [DataRow(0xcb)]
    public async Task Wai_InterruptsEnabled(int opcode)
    {
        using var run = await Code816.Run(Mode.A16X16, "wai", setup: e =>
        {
            e.SetVector(0xffee, 0x4000);
            e.Memory[0x4000] = 0xdb;
            e.InterruptMask = InterruptSource.Vsync;
            e.Memory[0x9f26] = 0x01;
        }, opcode: opcode);

        run.Compare()
            .Is(Registers.Sp, 0x1ec)
            .Is(MemoryAreas.Ram, 0x1ed, [0x00, 0x11, 0x08, 0x00])
            .Flags("I")
            .StoppedAt(0x4001)
            .AssertNoOtherChangesExceptIo();

        Assert.IsTrue(run.Emulator.Clock > 0x1000, "It didn't wait.");
    }
}
