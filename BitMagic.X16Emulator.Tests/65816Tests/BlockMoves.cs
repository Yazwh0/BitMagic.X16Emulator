using BitMagic.X16Emulator.Snapshot;

namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class BlockMoves
{
    // A is one less than how many, all 16 bits of it whatever size it is
    [TestMethod]
    [DataRow(0x54, "mvn $12,$34", Mode.A16X16, 0x3000, 0x4000, 0x3000, 0x4000, 0x3003, 0x4003)]
    [DataRow(0x54, "mvn $12,$34", Mode.A8X16, 0x3000, 0x4000, 0x3000, 0x4000, 0x3003, 0x4003)]
    [DataRow(0x54, "mvn $12,$34", Mode.A16X8, 0x30, 0x40, 0x30, 0x40, 0x33, 0x43)]
    [DataRow(0x54, "mvn $12,$34", Mode.Emulation, 0x30, 0x40, 0x30, 0x40, 0x33, 0x43)]
    [DataRow(0x44, "mvp $12,$34", Mode.A16X16, 0x3002, 0x4002, 0x3000, 0x4000, 0x2fff, 0x3fff)]
    [DataRow(0x44, "mvp $12,$34", Mode.A8X16, 0x3002, 0x4002, 0x3000, 0x4000, 0x2fff, 0x3fff)]
    [DataRow(0x44, "mvp $12,$34", Mode.A16X8, 0x32, 0x42, 0x30, 0x40, 0x2f, 0x3f)]
    [DataRow(0x44, "mvp $12,$34", Mode.Emulation, 0x32, 0x42, 0x30, 0x40, 0x2f, 0x3f)]
    public async Task ThreeBytes(int opcode, string code, Mode mode, int x, int y, int from, int to, int resultX, int resultY)
    {
        using var run = await Code816.Run(mode, code, cpu =>
        {
            (cpu.A, cpu.X, cpu.Y) = (0x0002, (uint)x, (uint)y);
            cpu.SetFlags("NC");
        }, e => e.Write(from, 0x11, 0x22, 0x33), opcode);

        run.Compare()
            .Is(MemoryAreas.Ram, to, [0x11, 0x22, 0x33])
            .Is(Registers.A, 0xffff)
            .Is(Registers.X, resultX)
            .Is(Registers.Y, resultY)
            .Is(Registers.Dbr, 0x34) // where it was going
            .Flags("NC")
            .StoppedAt(0x814, cycles: 7 * 3)
            .AssertNoOtherChangesExceptIo();
    }

    // which one to use if they overlap: moving down is n, and up is p
    [TestMethod]
    [DataRow("mvn $00,$00", 0x3001, 0x3000, new byte[] { 0x22, 0x33, 0x44, 0x44 })]
    [DataRow("mvp $00,$00", 0x3002, 0x3003, new byte[] { 0x11, 0x11, 0x22, 0x33 })]
    public async Task Overlap(string code, int x, int y, byte[] result)
    {
        using var run = await Code816.Run(Mode.A16X16, code, cpu => (cpu.A, cpu.X, cpu.Y) = (0x0002, (uint)x, (uint)y),
            e => e.Write(0x3000, 0x11, 0x22, 0x33, 0x44));

        CollectionAssert.AreEqual(result, run.Emulator.Memory.Slice(0x3000, 4).ToArray());
    }

    // it's an instruction for each byte, so interrupts get in part way and it carries on after. This is longer than a frame.
    [TestMethod]
    public async Task Interrupted()
    {
        var data = new byte[0x7000];
        new Random(816).NextBytes(data);

        using var run = await Code816.Run(Mode.A16X16, @"
                mvn $00,$00
                stp

                .org $900
                .a16
                pha
                inc $12
                lda #$01
                sta $9f27               ; clear VSYNC, and the high half is the line for a line interrupt
                pla
                rti", cpu => (cpu.A, cpu.X, cpu.Y) = (0x6fff, 0x1100, 0x1000),
            e =>
            {
                e.SetVector(0xffee, 0x900);
                e.InterruptMask = InterruptSource.Vsync;
                e.Memory[0x9f26] = 0x01;
                data.CopyTo(e.Memory[0x1100..]);
            });

        var cpu = (Cpu65816)run.Emulator.Cpu;
        Assert.IsTrue(run.Emulator.Memory[0x12] > 0, "There wasn't an interrupt.");
        Assert.AreEqual((0xffffu, 0x8100u, 0x8000u), (cpu.A, cpu.X, cpu.Y));
        Assert.AreEqual(0x01f0u, cpu.StackPointer);
        Assert.AreEqual(0x814u, cpu.Pc);
        CollectionAssert.AreEqual(data, run.Emulator.Memory.Slice(0x1000, 0x7000).ToArray());
    }
}
