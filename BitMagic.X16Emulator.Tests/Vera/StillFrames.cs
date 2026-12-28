using BitMagic.X16Emulator.TestHelper;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Reflection;
using System.Security.Cryptography;

namespace BitMagic.X16Emulator.Tests.Vera;

/// <summary>
/// Frames are only drawn if something has changed. Each test runs a program twice, once as usual and once with every
/// frame drawn, and every frame has to be the same in both. The picture is as busy as VERA gets, with the layers and
/// sprites running out of time, so anything taking VRAM from them shows.
/// </summary>
[TestClass]
public class StillFrames
{
    // still for 8 frames, the change part way down the screen, still for 8 more, the change again, and still again
    private static string Program(string change) => /*lang=bmasm*/ @"
                .machine CommanderX16R42
                .org $810
                sei
                stz IEN
                lda #$11            ; the sprites, from $2000
                sta ADDRx_H
                lda #$fc
                sta ADDRx_M
                stz ADDRx_L
                ldx #0
        .page0:
                lda $2000, x
                sta DATA0
                inx
                bne page0
        .page1:
                lda $2100, x
                sta DATA0
                inx
                bne page1

                lda #$13            ; 64x32 8bpp tiles on both layers, their maps and tiles are whatever is in VRAM
                sta L0_CONFIG
                sta L1_CONFIG
                stz L0_MAPBASE
                lda #$10
                sta L1_MAPBASE
                lda #$40
                sta L0_TILEBASE
                sta L1_TILEBASE
                lda #3
                sta L0_HSCROLL_L
                lda #$71            ; everything on
                sta DC_VIDEO

                stz ADDRx_H         ; no step
                jsr still
                jsr change
                jsr still
                jsr change
                jsr still
                stp

        .still:
                ldx #8
        .frame:
                lda #1
                sta ISR
        .wait:
                lda ISR
                and #1
                beq wait
                dex
                bne frame
                ldy #40             ; down to about line 200
        .down:
                dex
                bne down
                dey
                bne down
                rts

        .change:
" + change + /*lang=bmasm*/ @"
                rts";

    private const int FramesInAll = 24;

    [TestMethod]
    public async Task Nothing() => AssertSkips(await Compare("nop"));

    [TestMethod]
    public async Task Scroll() => AssertSkips(await Compare("inc L0_HSCROLL_L"));

    [TestMethod]
    public async Task Border_And_Scale() => AssertSkips(await Compare(/*lang=bmasm*/ @"
                lda #100
                sta DC_HSCALE
                lda #2
                sta CTRL
                lda #20
                sta DC_HSTART
                stz CTRL"));

    [TestMethod]
    public async Task Layer_Off_And_On() => AssertSkips(await Compare(/*lang=bmasm*/ @"
                lda DC_VIDEO
                eor #$10
                sta DC_VIDEO"));

    [TestMethod]
    public async Task Palette() => AssertSkips(await Compare(/*lang=bmasm*/ @"
                lda #$11
                sta ADDRx_H
                lda #$fa
                sta ADDRx_M
                lda #2
                sta ADDRx_L
        .colours:
                inc $30
                lda $30
                sta DATA0
                inx
                bne colours"));

    [TestMethod]
    public async Task Vram() => AssertSkips(await Compare(/*lang=bmasm*/ @"
                lda #$10
                sta ADDRx_H
                lda #$02
                sta ADDRx_M
        .tiles:
                stx DATA0
                inx
                bne tiles"));

    // the address is set the first time and the data written the second, so the data has to count as a change by itself
    [TestMethod]
    [DataRow("DATA0", 0)]
    [DataRow("DATA1", 1)]
    public async Task Data_Alone(string port, int addrSel)
    {
        var result = await Compare(/*lang=bmasm*/ $@"
                lda $33
                bne data
                inc $33
                lda #{addrSel}
                sta CTRL
                lda #$01
                sta ADDRx_H
                lda #$fa
                sta ADDRx_M
                lda #$24            ; colour 18
                sta ADDRx_L
                rts
        .data:
                lda #$5a
                sta {port}");

        AssertSkips(result);
        Assert.AreNotEqual(result.Frames[^10], result.Frames[^1], "The colour should have changed.");
    }

    [TestMethod]
    public async Task Reads_Take_Time_From_The_Layers()
    {
        var result = await Compare(/*lang=bmasm*/ @"
        .reads:
                lda DATA0
                bit DATA1
                inx
                bne reads");

        AssertSkips(result);
        Assert.IsTrue(result.Frames.Distinct().Count() > 2, "The reads should have shown.");
    }

    [TestMethod]
    public async Task Addresses_Take_Time_From_The_Layers()
    {
        var result = await Compare(/*lang=bmasm*/ @"
        .addresses:
                stz ADDRx_L
                stz ADDRx_L
                inx
                bne addresses");

        AssertSkips(result);
        Assert.IsTrue(result.Frames.Distinct().Count() > 2, "The address writes should have shown.");
    }

    [TestMethod]
    public async Task Sprites_Move() => AssertSkips(await Compare(/*lang=bmasm*/ @"
                lda #$11
                sta ADDRx_H
                lda #$fc
                sta ADDRx_M
                lda #2
                sta ADDRx_L
                lda #77
                sta DATA0"));

    [TestMethod]
    public async Task Scanline_Reads() => await Compare(/*lang=bmasm*/ @"
        .lines:
                lda IRQLINE_L
                sta $31
                lda IEN
                sta $32
                inx
                bne lines");

    [TestMethod]
    public async Task Interrupts_Audio_And_Spi_Arent_Changes()
    {
        var result = await Compare(/*lang=bmasm*/ @"
                lda #1
                sta CTRL
                stz CTRL
                stz IRQLINE_L
                stz IEN
                stz AUDIO_RATE
                stz AUDIO_CTRL
                stz SPI_CTRL
                stz $9f40");

        AssertSkips(result);
        Assert.AreEqual((await Compare("nop")).Drawn, result.Drawn);
    }

    [TestMethod]
    public async Task Collisions_Are_Found_Every_Frame()
    {
        var result = await Compare("nop", collide: true);

        Assert.IsTrue(result.Drawn >= FramesInAll);
        Assert.IsTrue(result.Isr.TakeLast(FramesInAll - 4).All(i => (i & 0xf4) != 0), "Every frame should have a collision.");
    }

    [TestMethod]
    public async Task Edits_While_Stopped()
    {
        using var plain = await Still();
        using var every = await Still();
        DrawEveryFrame(every);

        foreach (var emulator in new[] { plain, every })
        {
            emulator.SetBeamBreakpoints([Emulator.BeamOffset(0, 240)]);
            RunToBreakpoint(emulator);
            Assert.AreEqual(240, emulator.Vera.Beam_Y);

            var before = Hash(emulator);
            Edit(emulator);

            RunToBreakpoint(emulator);
            Assert.AreNotEqual(before, Hash(emulator), "The edit should have shown.");
            RunToBreakpoint(emulator);
        }

        AssertSame(every, plain);
    }

    [TestMethod]
    public async Task Edits_While_Running()
    {
        using var plain = await Still();
        using var every = await Still();
        DrawEveryFrame(every);

        foreach (var emulator in new[] { plain, every })
        {
            var frame = 0;
            emulator.FrameDone += e =>
            {
                if (++frame != 6)
                    return;

                Edit(e);
                e.DisplayChanged();
            };

            var before = Hash(emulator);
            RunFrames(emulator, 12);
            Assert.AreNotEqual(before, Hash(emulator), "The edit should have shown.");
        }

        AssertSame(every, plain);
    }

    [TestMethod]
    public async Task Breakpoint_Part_Way_Down()
    {
        using var plain = await Still();
        using var every = await Still();
        DrawEveryFrame(every);

        foreach (var emulator in new[] { plain, every })
        {
            RunFrames(emulator, 7);
            emulator.SetBeamBreakpoints([Emulator.BeamOffset(300, 123)]);
            RunToBreakpoint(emulator);
            Assert.AreEqual(123, emulator.Vera.Beam_Y);
        }

        AssertSame(every, plain);
    }

    [TestMethod]
    public async Task Save_And_Restore()
    {
        using var plain = await Still();
        using var every = await Still();
        DrawEveryFrame(every);

        foreach (var emulator in new[] { plain, every })
        {
            RunFrames(emulator, 7);
            var saved = emulator.SaveState();

            RunFrames(emulator, 3);
            Edit(emulator);
            RunFrames(emulator, 3);

            emulator.RestoreState(saved);
            RunFrames(emulator, 7);
        }

        AssertSame(every, plain);
    }

    private sealed record Result(List<string> Frames, List<int> Isr, int Drawn);

    // runs the change as usual and with every frame drawn, checking each frame is the same
    private static async Task<Result> Compare(string change, bool collide = false)
    {
        using var plain = Busy(collide);
        using var every = Busy(collide);

        var drawn = 0;
        var frames = Record(plain, () => drawn++);
        var everyDrawn = 0;
        var everyFrames = Record(every, () => everyDrawn++);
        DrawEveryFrame(every);

        await X16Test.Code(Program(change)).Run(plain);
        await X16Test.Code(Program(change)).Run(every);

        Assert.IsTrue(frames.Hashes.Count >= FramesInAll);
        Assert.AreEqual(everyFrames.Hashes.Count, everyDrawn, "Every frame should have been drawn.");
        CollectionAssert.AreEqual(everyFrames.Hashes, frames.Hashes);
        CollectionAssert.AreEqual(everyFrames.Isr, frames.Isr);
        AssertSame(every, plain);

        return new Result(frames.Hashes, frames.Isr, drawn);
    }

    private static (List<string> Hashes, List<int> Isr) Record(Emulator emulator, Action drawn)
    {
        var hashes = new List<string>();
        var isr = new List<int>();

        emulator.FrameDone += e =>
        {
            if (e.RenderReady)
                drawn();
            e.RenderReady = false;

            hashes.Add(Hash(e));
            isr.Add(e.Memory[0x9f27]);
        };

        return (hashes, isr);
    }

    private static void DrawEveryFrame(Emulator emulator) => emulator.FrameDone += e => e.DisplayChanged();

    private static void AssertSkips(Result result) =>
        Assert.IsTrue(result.Drawn <= result.Frames.Count / 2, $"{result.Drawn} of {result.Frames.Count} frames were drawn.");

    private static void AssertSame(Emulator expected, Emulator actual)
    {
        Assert.IsNull(expected.FrameDoneError);
        Assert.IsNull(actual.FrameDoneError);
        Assert.IsTrue(expected.DisplayRaw.SequenceEqual(actual.DisplayRaw), "The display is different.");
        Assert.IsTrue(LineBuffers(expected).SequenceEqual(LineBuffers(actual)), "The line buffers are different.");
        Assert.AreEqual("", string.Join(", ", State(expected).Except(State(actual)).Concat(State(actual).Except(State(expected)))), "The state is different.");
    }

    // The line being shown then the line being drawn, for each of the 6 buffers. The two halves change places every line,
    // and a frame has an odd number of lines, so which is which depends on how many frames have been drawn.
    private static byte[] LineBuffers(Emulator emulator)
    {
        const int half = 2048;
        var first = (int)(emulator.State.Buffer_Render_Position & half);

        return Enumerable.Range(0, 6)
            .SelectMany(i => new[] { i * half * 2 + first, i * half * 2 + (first ^ half) })
            .SelectMany(i => emulator.DisplayBuffer.Slice(i, half).ToArray())
            .ToArray();
    }

    // everything in the state but where things are in the host's memory and its time, and which line buffer is which
    private static List<string> State(Emulator emulator)
    {
        object state = emulator.State;
        string[] ignore = ["DisplayDirty", "RenderReady", "BaseTicks", "Clock_Pause", "Debug_Pos", "CurrentBankAddress", "WrapperFlags"];

        return typeof(Emulator.CpuState).GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
            .Where(i => !i.Name.Contains("Ptr", StringComparison.OrdinalIgnoreCase) && !ignore.Contains(i.Name))
            .Select(i => (i.Name, Value: i.GetValue(state)))
            .Select(i => i.Name switch
            {
                "Buffer_Render_Position" => $"{i.Name}: {(uint)i.Value! & 0x7ff}",
                "Sprite_Half" => $"{i.Name}: {(uint)i.Value! ^ (emulator.State.Buffer_Render_Position & 0x800)}",
                "Scale_x" => $"{i.Name}: {(uint)i.Value! ^ (emulator.State.Buffer_Render_Position & 0x800) << 16}",
                _ => $"{i.Name}: {i.Value}"
            })
            .Concat(emulator.Cpu.Registers.Select(i => $"{i.Name}: {i.Get()}"))
            .Append($"Flags: {emulator.Cpu.FlagsText()}")
            .ToList();
    }

    private static string Hash(Emulator emulator) => Convert.ToHexString(MD5.HashData(emulator.DisplayRaw));

    private static Emulator Busy(bool collide = false)
    {
        var emulator = new Emulator(); // caller disposes
        emulator.InterruptMask = InterruptSource.None;

        var random = new Random(32);
        random.NextBytes(emulator.Vera.Vram[..0x1f000]);

        // 64 sprites, 64x64 and 8bpp, spread down the screen so every line has more than there's time for
        for (var i = 0; i < 64; i++)
        {
            var sprite = emulator.Memory.Slice(0x2000 + i * 8, 8);
            sprite[0] = (byte)(i * 8);
            sprite[1] = 0x80;
            sprite[2] = (byte)(i * 9);
            sprite[3] = 0;
            sprite[4] = (byte)(i * 29);
            sprite[5] = (byte)(i * 29 >> 8 & 1);
            sprite[6] = (byte)((collide ? 0x10 : 0) | 0x0c);
            sprite[7] = 0xf0;
        }

        return emulator;
    }

    // stopped at the stp at the end of the program, then on into a loop that does nothing
    private static async Task<Emulator> Still()
    {
        var emulator = Busy();
        await X16Test.Code(Program("nop")).Run(emulator);
        emulator.Memory[0x400] = 0x4c; // jmp $400
        emulator.Memory[0x401] = 0x00;
        emulator.Memory[0x402] = 0x04;
        emulator.Pc = 0x400;

        return emulator;
    }

    private static void Edit(Emulator emulator)
    {
        for (var i = 0; i < 0x4000; i++)
            emulator.Vera.Vram[i] ^= 0x55;
    }

    private static void RunFrames(Emulator emulator, uint count)
    {
        emulator.Vera.Frame_Count_Breakpoint = emulator.Vera.Frame_Count + count;
        RunToBreakpoint(emulator);
    }

    private static void RunToBreakpoint(Emulator emulator) =>
        Assert.AreEqual(Emulator.EmulatorResult.Breakpoint, emulator.EmulateWithTimeout());
}
