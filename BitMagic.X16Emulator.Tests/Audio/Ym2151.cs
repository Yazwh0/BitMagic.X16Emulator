using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Audio;

// each emulator has its own YM2151
[TestClass]
public class Ym2151
{
    private const int Status = 0x9f41;
    private const byte TimerA = 0b0000_0001;

    // stops, starts timer A if asked, stops again after long enough for it to finish
    private static string Code(bool timer) => /*lang=bmasm*/ $@"
                .machine CommanderX16R40
                .org $810
                sei             ; the timer asks for an interrupt too, and there's nothing to handle it
                stp
{(timer ? @"
                ldx #$10        ; timer A, as short as it goes
                lda #$ff
                jsr write
                ldx #$11
                lda #$03
                jsr write
                ldx #$14        ; start it, and set the flag in the status when it's done
                lda #$05
                jsr write" : "")}
                jsr wait
                jsr wait
                stp

                .proc write
.busy:
                bit $9f41
                bmi busy
                stx $9f40
                nop
                nop
                nop
                sta $9f41
                rts
                .endproc

                .proc wait
                ldy #0
.loop:
                nop
                nop
                iny
                bne loop
                rts
                .endproc";

    private static async Task<Emulator> Start(bool timer) => (await X16Test.Code(Code(timer)).Run()).Emulator;

    private static void CarryOn(Emulator emulator) =>
        Assert.AreEqual(Emulator.EmulatorResult.DebugOpCode, emulator.EmulateWithTimeout());

    [TestMethod]
    public async Task Status_Updated()
    {
        using var emulator = await Start(false);
        emulator.Memory[Status] = 0xee;

        CarryOn(emulator);

        Assert.AreEqual(0, emulator.Memory[Status]);
    }

    [TestMethod]
    public async Task Timer()
    {
        using var emulator = await Start(true);

        CarryOn(emulator);

        Assert.AreEqual(TimerA, emulator.Memory[Status]);
    }

    [TestMethod]
    public async Task TwoEmulators_OnlyTheOneRunningIsStepped()
    {
        using var first = await Start(false);
        using var second = await Start(false);
        first.Memory[Status] = 0xee;
        second.Memory[Status] = 0xee;

        CarryOn(first);

        Assert.AreEqual(0, first.Memory[Status]);
        Assert.AreEqual(0xee, second.Memory[Status]);
    }

    [TestMethod]
    public async Task TwoEmulators_KeepTheirOwnRegisters()
    {
        using var first = await Start(true);
        using var second = await Start(false);

        CarryOn(first);
        CarryOn(second);

        Assert.AreEqual(TimerA, first.Memory[Status]);
        Assert.AreEqual(0, second.Memory[Status]);
    }

    [TestMethod]
    public async Task InParallel()
    {
        const int count = 8;
        using var ready = new Barrier(count);

        // threads of their own, so they really are all running at once
        var runs = Enumerable.Range(0, count).Select(i => Task.Factory.StartNew(() =>
        {
            var timer = i % 2 == 0;
            var wrong = 0;

            try
            {
                for (var j = 0; j < 20; j++)
                {
                    using var emulator = Start(timer).GetAwaiter().GetResult();
                    ready.SignalAndWait();

                    if (emulator.EmulateWithTimeout() != Emulator.EmulatorResult.DebugOpCode || emulator.Memory[Status] != (timer ? TimerA : 0))
                        wrong++;

                    ready.SignalAndWait(); // nobody's disposed of while another's running
                }
            }
            finally
            {
                ready.RemoveParticipant(); // so a failure doesn't leave the others waiting
            }

            return wrong;
        }, TaskCreationOptions.LongRunning)).ToArray();

        Assert.AreEqual(0, (await Task.WhenAll(runs)).Sum());
    }
}
