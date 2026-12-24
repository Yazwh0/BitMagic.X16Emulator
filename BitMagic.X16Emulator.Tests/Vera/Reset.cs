using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Runtime.InteropServices;

namespace BitMagic.X16Emulator.Tests.Vera;

// A write of CTRL with bit 7 set has VERA reload its FPGA. Until it's done it's off the bus and dark, then it's as at
// power on but for VRAM, and starts at the top of the frame.
[TestClass]
public class Reset
{
    // waits for VERA to come back: DC_HSCALE reads 0 until then, and $80 after
    private const string WaitForVera = @"
        .wait:
                lda DC_HSCALE
                beq wait";

    [TestMethod]
    public async Task OffTheBus()
    {
        using var emulator = new Emulator();
        emulator.Vera.Vram[0] = 0x42;

        await X16TestHelper.Emulate(@"
                .machine CommanderX16R40
                .org $810
                lda #$80
                sta CTRL

                lda DATA0
                sta $02
                lda IRQLINE_L           ; the scanline when read
                sta $03
                lda DC_HSCALE
                sta $04

                lda #$ff
                sta DC_BORDER
                sta ADDRx_L
                sta IEN
                inc ADDRx_M
                stp",
                emulator);

        Assert.IsTrue(emulator.Vera.Resetting);
        Assert.AreEqual(0, emulator.Memory[0x02]);
        Assert.AreEqual(0, emulator.Memory[0x03]);
        Assert.AreEqual(0, emulator.Memory[0x04]);

        for (var i = 0x9f20; i < 0x9f40; i++)
            Assert.AreEqual(0, emulator.Memory[i], $"${i:X4}");

        Assert.AreEqual(0, emulator.Vera.Dc_Border);
        Assert.AreEqual(0, emulator.Vera.Data0_Address);
        Assert.IsFalse(emulator.Vera.Interrupt_VSync);
    }

    [TestMethod]
    public async Task BackAsAtPowerOn()
    {
        using var emulator = new Emulator();
        emulator.Vera.Vram[0x1234] = 0x99;

        var start = emulator.Clock;

        await X16TestHelper.Emulate(@"
                .machine CommanderX16R40
                .org $810
                sei
                lda #$71                ; VGA, layer 0 and sprites
                sta DC_VIDEO
                lda #$40
                sta DC_HSCALE
                lda #5
                sta DC_BORDER
                lda #$07
                sta IEN

                lda #$11                ; palette entry 1, through DATA0
                sta ADDRx_H
                lda #$fa
                sta ADDRx_M
                lda #$02
                sta ADDRx_L
                lda #$12
                sta DATA0
                lda #$fc                ; sprite 0's depth
                sta ADDRx_M
                lda #$06
                sta ADDRx_L
                lda #$0c
                sta DATA0

                lda #$80
                sta CTRL
" + WaitForVera + @"
                stp",
                emulator);

        Assert.IsFalse(emulator.Vera.Resetting);

        // the registers
        Assert.AreEqual(0x00, emulator.Memory[0x9f20]);     // ADDRx
        Assert.AreEqual(0x00, emulator.Memory[0x9f21]);
        Assert.AreEqual(0x00, emulator.Memory[0x9f22]);
        Assert.AreEqual(0x00, emulator.Memory[0x9f25]);     // CTRL
        Assert.AreEqual(0x00, emulator.Memory[0x9f26]);     // IEN
        Assert.AreEqual(0x08, emulator.Memory[0x9f29] & 0x7f); // DC_VIDEO: 240P, output off. Bit 7 is the field.
        Assert.AreEqual(0x80, emulator.Memory[0x9f2a]);     // DC_HSCALE
        Assert.AreEqual(0x80, emulator.Memory[0x9f2b]);     // DC_VSCALE
        Assert.AreEqual(0x00, emulator.Memory[0x9f2c]);     // DC_BORDER

        Assert.AreEqual(8u, emulator.Vera.VideoOutput);
        Assert.IsFalse(emulator.Vera.Layer0Enable);
        Assert.IsFalse(emulator.Vera.SpriteEnable);
        Assert.AreEqual(640, emulator.Vera.Dc_HStop);
        Assert.AreEqual(480, emulator.Vera.Dc_VStop);

        // the palette is the default again, and the sprite attributes VERA has are 0, but VRAM still has what was there
        using var fresh = new Emulator();
        await X16TestHelper.Emulate(@"
                .machine CommanderX16R40
                .org $810
                stp", fresh);
        CollectionAssert.AreEqual(MemoryMarshal.AsBytes(fresh.Palette).ToArray(), MemoryMarshal.AsBytes(emulator.Palette).ToArray());
        Assert.AreEqual(0u, emulator.Sprites[0].Depth);
        Assert.AreEqual(0x99, emulator.Vera.Vram[0x1234]);
        Assert.AreEqual(0x12, emulator.Vera.Vram[0x1fa02]);
        Assert.AreEqual(0x0c, emulator.Vera.Vram[0x1fc06]);

        // it's back at the top of the frame, after the reset's time and the rest of the line it ended on
        Assert.AreEqual(0, emulator.Vera.Beam_Y);
        Assert.IsTrue(emulator.Vera.Beam_X < 100, $"Beam X {emulator.Vera.Beam_X}");
        Assert.AreEqual(0ul, emulator.Vera.Cpu_YPos);
        var taken = emulator.Clock - start;
        Assert.IsTrue(taken > Emulator.VeraState.ResetCycles && taken < Emulator.VeraState.ResetCycles + 256 + 200, $"Took {taken} cycles");
    }

    [TestMethod]
    public async Task NoInterrupts()
    {
        using var emulator = new Emulator();

        emulator.InterruptHit = InterruptSource.None;
        emulator.InterruptMask = InterruptSource.None;
        emulator.RomBank[0x3ffe] = 0x00;
        emulator.RomBank[0x3fff] = 0x09;

        // a vsync interrupt is waiting when VERA resets, then the CPU takes interrupts: there are none, then or after
        await X16TestHelper.Emulate(@"
                .machine CommanderX16R40
                .org $810
                sei
                lda #$01
                sta IEN
        .vsync:
                lda ISR
                and #$01
                beq vsync

                lda #$80
                sta CTRL
                cli
" + WaitForVera + @"
                ldy #$ff                ; a couple of frames after
        .y_loop:
                ldx #$ff
        .x_loop:
                dex
                bne x_loop
                dey
                bne y_loop
                stp
                .org $900
                stp",
                emulator);

        Assert.AreNotEqual(0x901, emulator.Pc);
        Assert.IsFalse(emulator.Vera.Resetting);
    }

    // the right half of the screen is border, red, then VERA resets and the program waits a couple of frames: it's all
    // black. Without the reset the border shows, so it's the reset that's made it black.
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Dark(bool reset)
    {
        using var emulator = new Emulator();

        await X16TestHelper.Emulate(@"
                .machine CommanderX16R40
                .org $810
                lda #$01
                sta DC_VIDEO
                lda #2
                sta DC_BORDER
                sta CTRL                ; DCSEL 1
                lda #80                 ; DC_HSTOP 320
                sta DC_HSTOP
                lda #0
                sta CTRL

                lda #" + (reset ? "$80" : "$00") + @"
                sta CTRL

                ldy #$ff
        .y_loop:
                ldx #$ff
        .x_loop:
                dex
                bne x_loop
                dey
                bne y_loop
                stp",
                emulator);

        Assert.AreEqual(reset, emulator.Vera.Resetting);

        var planes = MemoryMarshal.Cast<byte, uint>(emulator.DisplayRaw);
        const int planeSize = 800 * 525;
        var red = MemoryMarshal.Cast<BitMagic.Common.PixelRgba, uint>(emulator.Palette)[2];
        for (var y = 0; y < 480; y++)                       // what's visible, the rest isn't drawn
            for (var x = 0; x < 640; x++)
            {
                var i = y * 800 + x;
                if (!reset)
                {
                    if (x >= 320)
                        Assert.AreEqual(red, planes[i], $"Border at line {y}, dot {x}");
                    continue;
                }

                Assert.AreEqual(0xff000000, planes[i], $"Background at line {y}, dot {x}");
                for (var p = 1; p < 6; p++)
                    Assert.AreEqual(0u, planes[p * planeSize + i], $"Plane {p} at line {y}, dot {x}");
            }
    }

    [TestMethod]
    public async Task Snapshot()
    {
        using var emulator = new Emulator();

        // stops while VERA's resetting, then waits for it to come back
        await X16TestHelper.Emulate(@"
                .machine CommanderX16R40
                .org $810
                lda #$80
                sta CTRL
                stp
" + WaitForVera + @"
                stp",
                emulator);

        Assert.IsTrue(emulator.Vera.Resetting);
        var saved = emulator.SaveState();

        using var file = new MemoryStream();
        SavedStateFile.Write(file, saved, new SnapshotFileInfo());
        file.Position = 0;
        var contents = SavedStateFile.Read(file);

        using var restored = new Emulator();
        Assert.IsTrue(restored.CanRestore(contents.State, out var error), error);
        restored.RestoreState(contents.State);
        Assert.IsTrue(restored.Vera.Resetting);
        Assert.AreEqual(emulator.Vera.ResetEnd, restored.Vera.ResetEnd);

        Assert.AreEqual(Emulator.EmulatorResult.DebugOpCode, emulator.EmulateWithTimeout());
        Assert.AreEqual(Emulator.EmulatorResult.DebugOpCode, restored.EmulateWithTimeout());

        Assert.IsFalse(restored.Vera.Resetting);
        Assert.AreEqual(0x80, restored.Memory[0x9f2a]);
        Assert.AreEqual(emulator.Clock, restored.Clock);
        Assert.AreEqual(emulator.Vera.Beam_Position, restored.Vera.Beam_Position);
    }
}
