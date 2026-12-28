using BitMagic.X16Emulator.Snapshot;
using BitMagic.X16Emulator.TestHelper;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Vera;

/// <summary>
/// A write to VERA happens on the instruction's last cycle, so the display changes from that cycle, not the cycle the
/// instruction started on. Each test runs the same program, so the write instruction starts on the same clock, and
/// changes palette entry 0 (the background, with no layers on) mid-line with a different instruction. The dot the
/// colour changes on is compared with STA abs, which writes on its 4th cycle. A cycle is 3.125 dots.
/// </summary>
[TestClass]
public class WriteCycle
{
    private const int StaAbsCycles = 4;
    private const double DotsPerCycle = 3.125;

    // X, Y and the zp pointer are set so every addressing mode below reaches DATA0 ($9F23).
    private static string Program(string write) => /*lang=bmasm*/ $@"
            .machine CommanderX16R42
            .org $810
                sei
                lda #$01
                sta DC_VIDEO        ; VGA, no layers or sprites, so the background is palette 0

                lda #$f4
                sta $02
                lda #$9e
                sta $03             ; ($02) is $9ef4, +Y crosses a page to $9f23

                ldy #20             ; on to about line 100
            .outer:
                ldx #0
            .inner:
                dex
                bne inner
                dey
                bne outer

                ldx #$23            ; $9f00,x is $9f23 without a page cross
                ldy #$2f            ; $9ef4,y is $9f23 with a page cross
                lda #$0f            ; blue

                {write}

                ldx #0              ; a few lines on, so the change has been drawn
            .wait:
                dex
                bne wait
                stp";

    [TestMethod]
    public async Task Sta_AbsX_NoPageCross() => await AssertCycles("sta $9f00, x", 5);

    [TestMethod]
    public async Task Sta_AbsY_PageCross() => await AssertCycles("sta $9ef4, y", 5);

    [TestMethod]
    public async Task Sta_IndY() => await AssertCycles("sta ($02), y", 6);

    [TestMethod]
    public async Task Inc_Abs() => await AssertCycles("inc DATA0", 6);

    [TestMethod]
    public async Task Inc_AbsX() => await AssertCycles("inc $9f00, x", 7);

    /// <summary>
    /// The clock still goes up by the instruction's cycles, whether the write is to IO, RAM or ROM.
    /// </summary>
    [TestMethod]
    [DataRow("sta DATA0")]
    [DataRow("sta $0400")]
    [DataRow("sta $c000")]
    [DataRow("inc DATA0")]
    [DataRow("inc $0400")]
    [DataRow("inc $c000")]
    public async Task Clock_IsUnchanged(string write)
    {
        using var run = await X16Test.Code($@"
            .machine CommanderX16R42
            .org $810
                {write}
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fa00;
            })
            .Run();

        var cycles = write.StartsWith("sta") ? 4 : 6;

        run.Compare()
            .StoppedAt(0x814, cycles: cycles)
            .CanChange(MemoryAreas.Ram, 0x0400)
            .CanChange(MemoryAreas.Vram, 0x1fa00)
            .AssertNoOtherChangesExceptIo();
    }

    private static async Task AssertCycles(string write, int cycles)
    {
        var expected = (cycles - StaAbsCycles) * DotsPerCycle;
        var actual = await DotsAfterStaAbs(write);

        // the renderer works in whole dots, so within one
        Assert.IsTrue(Math.Abs(actual - expected) <= 1, $"Expected about {expected} dots after STA abs, was {actual}.");
    }

    private static int? _staAbsDot;

    private static async Task<int> DotsAfterStaAbs(string write)
    {
        _staAbsDot ??= await ChangeDot("sta DATA0");
        return await ChangeDot(write) - _staAbsDot.Value;
    }

    // the first dot of the frame the background isn't black
    private static async Task<int> ChangeDot(string write)
    {
        using var run = await X16Test.Code(Program(write))
            .Setup(e =>
            {
                e.InterruptMask = InterruptSource.None;
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x1fa00;   // palette 0, green and blue
            })
            .Run();
        var emulator = run.Emulator;

        var display = emulator.Display;
        for (var i = 0; i < Emulator.BeamWidth * Emulator.BeamVsyncLine; i++)
        {
            var pixel = display[i];
            if (pixel.R != 0 || pixel.G != 0 || pixel.B != 0)
            {
                var x = i % Emulator.BeamWidth;
                var y = i / Emulator.BeamWidth;
                Assert.IsTrue(x < 640 && y > 50 && y < 200, $"The change should be mid-line, around line 100, was at {x}, {y}.");
                return i;
            }
        }

        Assert.Fail("The background never changed.");
        return 0;
    }
}
