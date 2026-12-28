using BitMagic.X16Emulator.Snapshot;
using static BitMagic.X16Emulator.Emulator.VeraState;

namespace BitMagic.X16Emulator.Tests.Opcodes65816;

// 16 bits is two cycles on the bus, and io sees each of them. So a 16 bit DATA0 is a byte of DATA0, then one of DATA1.
[TestClass]
public class Io
{
    // $00 to $3f, with each port moving on by 1 from here
    private const int Port0 = 0x00001, Port1 = 0x00010;

    private static Task<X16TestRun> Run(Mode mode, string code, Action<Cpu65816>? registers = null, Action<Emulator>? setup = null) =>
        Code816.Run(mode, code, registers, e =>
        {
            for (var i = 0; i < 0x40; i++)
                e.Vera.Vram[i] = (byte)i;

            (e.Vera.Data0_Address, e.Vera.Data0_Step) = (Port0, 1);
            (e.Vera.Data1_Address, e.Vera.Data1_Step) = (Port1, 1);
            setup?.Invoke(e);
        });

    [TestMethod]
    [DataRow("lda DATA0", 0x0000)]
    [DataRow("lda $23", 0x9f00)]   // the direct page can be over io
    [DataRow("lda $019f23", 0x0000)]
    public async Task Read(string code, int d)
    {
        using var run = await Run(Mode.A16X16, code, cpu => cpu.D = (uint)d);

        run.Compare()
            .Is(Registers.A, 0x1001)
            .Data0(Port0 + 1, step: 1, reads: 0x02)
            .Data1(Port1 + 1, step: 1, reads: 0x11)
            .Flags("")
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    [DataRow("sta DATA0", 0x0000)]
    [DataRow("sta $23", 0x9f00)]
    [DataRow("sta $019f23", 0x0000)]
    public async Task Write(string code, int d)
    {
        using var run = await Run(Mode.A16X16, code, cpu => (cpu.A, cpu.D) = (0x8765, (uint)d));

        run.Compare()
            .Is(MemoryAreas.Vram, Port0, 0x65)
            .Is(MemoryAreas.Vram, Port1, 0x87)
            .Data0(Port0 + 1, step: 1, reads: 0x02)
            .Data1(Port1 + 1, step: 1, reads: 0x11)
            .Flags("")
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Write_8Bit_IsOnePort()
    {
        using var run = await Run(Mode.A8X8, "sta DATA0", cpu => cpu.A = 0x8765);

        run.Compare()
            .Is(MemoryAreas.Vram, Port0, 0x65)
            .Data0(Port0 + 1, step: 1)
            .Data1(Port1, step: 1)
            .Flags("")
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Write_Address()
    {
        using var run = await Run(Mode.A16X16, "lda #$1234\nsta ADDRx_L");

        run.Compare()
            .Is(Registers.A, 0x1234)
            .Data0(0x01234, step: 1)
            .Flags("")
            .AssertNoOtherChangesExceptIo();
    }

    // The CPU says when it isn't really using the bus, but I don't think the X16 looks. So the cycle that's for adding a 16 bit
    // index, or for a write's page crossing, reads the port as well.
    [TestMethod]
    [DataRow("lda $9f13,x", Mode.A8X8, 0x10, 1)]        // no cycle for it
    [DataRow("lda $9f13,x", Mode.A8X16, 0x10, 2)]
    [DataRow("sta $9f13,x", Mode.A8X8, 0x10, 2)]
    [DataRow("lda $9e24,x", Mode.A8X8, 0xff, 1)]        // it's of $9e23
    public async Task Indexed(string code, Mode mode, int x, int times)
    {
        using var run = await Run(mode, code, cpu => cpu.X = (uint)x);

        Assert.AreEqual(Port0 + times, run.Emulator.Vera.Data0_Address);
    }

    // read, then the cycle to change it, then the write. That cycle is another read in native mode, and a write of what was
    // there in emulation mode.
    [TestMethod]
    [DataRow(Mode.A8X8, new byte[] { 0x11, 0x22, 0x12 })]
    [DataRow(Mode.Emulation, new byte[] { 0x11, 0x11, 0x12 })]
    public async Task Modify(Mode mode, byte[] result)
    {
        using var run = await Run(mode, "inc DATA0", setup: e =>
        {
            e.Write(0x9f23, 0x11); // it's already been fetched from the first address
            new byte[] { 0x11, 0x22, 0x33 }.CopyTo(e.Vera.Vram[Port0..]);
        });

        Assert.AreEqual(Port0 + 3, run.Emulator.Vera.Data0_Address);
        CollectionAssert.AreEqual(result, run.Emulator.Vera.Vram.Slice(Port0, 3).ToArray());
    }

    // the two bank registers are next to each other
    [TestMethod]
    public async Task Banks()
    {
        using var run = await Code816.Run(Mode.A16X16, "lda #$0305\nsta $00\nldx $a000\nldy $c000", setup: e =>
        {
            e.RamBank[5 * 0x2000] = 0x12;
            e.RamBank[5 * 0x2000 + 1] = 0x34;
            e.RomBank[3 * 0x4000] = 0x56;
            e.RomBank[3 * 0x4000 + 1] = 0x78;
        });

        var cpu = (Cpu65816)run.Emulator.Cpu;
        Assert.AreEqual((0x3412u, 0x7856u), (cpu.X, cpu.Y));
        Assert.AreEqual((0x05, 0x03), (run.Emulator.Memory[0], run.Emulator.Memory[1]));
    }

    [TestMethod]
    public async Task Rom_CantBeWritten()
    {
        using var run = await Code816.Run(Mode.A16X16, "sta $bfff", cpu => cpu.A = 0x8765, e => e.RomBank[0] = 0x12);

        Assert.AreEqual(0x65, run.Emulator.Memory[0xbfff]);
        Assert.AreEqual(0x12, run.Emulator.Memory[0xc000]);
    }

    // The nop is as the first instruction after a stop ignores breakpoints, so it can carry on from one.
    // A breakpoint on the first byte stops before the instruction, as they do for a 65C02
    [TestMethod]
    [DataRow("lda DATA0", VeraBreakpointType.Read)]
    [DataRow("sta DATA0", VeraBreakpointType.Write)]
    public async Task VramBreakpoint_FirstByte(string code, VeraBreakpointType type)
    {
        using var run = await Run(Mode.A16X16, $"stp\nnop\n{code}", cpu => cpu.A = 0x8765, e => e.VramBreakpoints[Port0] = (byte)type);

        run.Emulator.EmulateWithTimeout();

        run.Compare()
            .ResultIs(Emulator.BreakpointSourceType.Vram)
            .Is(Registers.Pc, 0x812)
            .Data0(Port0, step: 1)
            .Data1(Port1, step: 1)
            .AssertNoOtherChangesExceptIo();
    }

    // but by the second byte something's happened which can't be put back, so it stops after it
    [TestMethod]
    [DataRow("lda DATA0", VeraBreakpointType.Read, 0x1001, 0x01, 0x10)]
    [DataRow("sta DATA0", VeraBreakpointType.Write, 0x8765, 0x65, 0x87)]
    public async Task VramBreakpoint_SecondByte(string code, VeraBreakpointType type, int a, int vram0, int vram1)
    {
        using var run = await Run(Mode.A16X16, $"stp\nnop\n{code}", cpu => cpu.A = 0x8765, e => e.VramBreakpoints[Port1] = (byte)type);

        run.Emulator.EmulateWithTimeout();

        run.Compare()
            .ResultIs(Emulator.BreakpointSourceType.Vram)
            .Is(Registers.Pc, 0x815)
            .Is(Registers.A, a)
            .Is(MemoryAreas.Vram, Port0, vram0)
            .Is(MemoryAreas.Vram, Port1, vram1)
            .Data0(Port0 + 1, step: 1)
            .Data1(Port1 + 1, step: 1)
            .CanChange(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    // The display changes on the cycle of each write. As WriteCycle does for the 65C02, this changes the background part way
    // along a line, and compares where with an 8 bit sta on its 4th cycle. A cycle is 3.125 dots.
    [TestMethod]
    [DataRow("sep #$20\nnop\nlda #$0f\nsta DATA0", 2)]          // the nop
    [DataRow("sep #$20\nlda #$0f\ninc DATA0", 2)]               // the 6th cycle, not the 4th
    [DataRow("rep #$20\nlda #$000f\nsta DATA0", 1)]             // a 16 bit lda # is one more, and DATA0 is the first byte
    [DataRow("rep #$20\nlda #$0f01\nsta ADDRx_H", 2)]           // and here it's the second, after the top of its address
    public async Task WriteCycles(string write, int cyclesLater)
    {
        var expected = await ChangeDot("sep #$20\nlda #$0f\nsta DATA0") + cyclesLater * 3.125;
        var actual = await ChangeDot(write);

        // the renderer works in whole dots, so within one
        Assert.IsTrue(Math.Abs(actual - expected) <= 1, $"Changed at {actual}, expected about {expected}.");
    }

    // the first dot of the frame the background isn't black
    private static async Task<int> ChangeDot(string write)
    {
        using var run = await Code816.Run(Mode.A8X8, $@"
                sei
                lda #$01
                sta DC_VIDEO        ; VGA, no layers or sprites, so the background is palette 0
                ldy #20             ; on to about line 100
            .outer:
                ldx #0
            .inner:
                dex
                bne inner
                dey
                bne outer
                {write}
                sep #$20
                ldx #0              ; a few lines on, so the change has been drawn
            .wait:
                dex
                bne wait", setup: e =>
            {
                e.InterruptMask = InterruptSource.None;
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fa00;   // palette 0, green and blue
            });

        var display = run.Emulator.Display;
        for (var i = 0; i < Emulator.BeamWidth * Emulator.BeamVsyncLine; i++)
            if (display[i].R != 0 || display[i].G != 0 || display[i].B != 0)
                return i;

        throw new AssertFailedException("The background didn't change.");
    }
}
