using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class FrameDone
{
    // busy with every register, so a callback that clobbered one would show
    private const string Program = /*lang=bmasm*/ @"
                .machine CommanderX16R40
                .org $810
                ldx #0
                ldy #0
        .loop:
                inx
                txa
                adc $02
                sta $02
                bne skip
                iny
                sty $03
        .skip:
                php
                pla
                sta $04
                jmp loop";

    private const int Frames = 10;

    [TestMethod]
    public async Task Raised_Once_A_Frame()
    {
        var frames = new List<uint>();

        using var run = await X16Test.Code(Program)
            .Setup(e =>
            {
                e.FrameDone += done => frames.Add(done.Vera.Frame_Count);
                e.Vera.Frame_Count_Breakpoint = Frames;
            })
            .Expect(Emulator.EmulatorResult.Breakpoint)
            .Run();
        var emulator = run.Emulator;

        Assert.IsNull(emulator.FrameDoneError);
        CollectionAssert.AreEqual(Enumerable.Range(1, Frames).Select(i => (uint)i).ToList(), frames);
    }

    [TestMethod]
    public async Task Handler_Doesnt_Change_The_Run()
    {
        using var plain = new Emulator();
        using var hooked = new Emulator();

        var called = 0;
        hooked.FrameDone += _ =>
        {
            called++;
            // make sure the host does some real work, using registers and the stack
            var junk = new byte[1000];
            Random.Shared.NextBytes(junk);
        };

        plain.Vera.Frame_Count_Breakpoint = Frames;
        hooked.Vera.Frame_Count_Breakpoint = Frames;

        await X16Test.Code(Program).Expect(Emulator.EmulatorResult.Breakpoint).Run(plain);
        await X16Test.Code(Program).Expect(Emulator.EmulatorResult.Breakpoint).Run(hooked);

        Assert.AreEqual(Frames, called);
        Assert.AreEqual(plain.Clock, hooked.Clock);
        Assert.AreEqual(plain.Pc, hooked.Pc);
        Assert.AreEqual(plain.A, hooked.A);
        Assert.AreEqual(plain.X, hooked.X);
        Assert.AreEqual(plain.Y, hooked.Y);
        Assert.AreEqual(plain.StackPointer, hooked.StackPointer);
        Assert.IsTrue(plain.Memory[..0x200].SequenceEqual(hooked.Memory[..0x200]), "Zero page and stack should match.");
    }

    [TestMethod]
    public async Task Exception_Is_Kept_Not_Thrown()
    {
        using var run = await X16Test.Code(Program)
            .Setup(e =>
            {
                e.FrameDone += _ => throw new InvalidOperationException("from the handler");
                e.Vera.Frame_Count_Breakpoint = 3;
            })
            .Expect(Emulator.EmulatorResult.Breakpoint)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual("from the handler", emulator.FrameDoneError?.Message);
        Assert.AreEqual(3u, emulator.Vera.Frame_Count);
    }

    [TestMethod]
    public async Task No_Handler_Still_Runs()
    {
        using var run = await X16Test.Code(Program)
            .Setup(e => e.Vera.Frame_Count_Breakpoint = Frames)
            .Expect(Emulator.EmulatorResult.Breakpoint)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual((uint)Frames, emulator.Vera.Frame_Count);
    }
}
