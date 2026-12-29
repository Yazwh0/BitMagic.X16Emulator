using BitMagic.X16Emulator.Snapshot;

namespace BitMagic.X16Emulator.Tests.Opcodes65816;

/// <summary>
/// The real ROM running on a 65816. Like all booted tests they're inconclusive if there isn't one, see X16TestBoot.
/// </summary>
[TestClass]
public class Kernal
{
    private const string Cpu = "WDC65c816";

    private static bool OnScreen(Emulator emulator, string text)
    {
        // characters and colours from $1B000. The letters are 1 to 26 in screen codes.
        var screen = emulator.Vera.Vram.Slice(0x1b000, 0x4000).ToArray().Where((_, i) => i % 2 == 0).ToArray();
        return screen.AsSpan().IndexOf(text.Select(i => (byte)(i is >= 'A' and <= 'Z' ? i - 0x40 : i)).ToArray()) != -1;
    }

    // BASIC has loaded a program from the SD card and run it
    [TestMethod]
    public async Task BootsToBasic()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16
                .org $810
                stp").WithCpu(Cpu).Booted().Run();

        var cpu = (Cpu65816)run.Emulator.Cpu;
        Assert.IsTrue(OnScreen(run.Emulator, "BASIC"), "The start up message isn't there.");
        Assert.IsTrue(cpu.Emulation);
        Assert.AreEqual(0x01u, cpu.StackPointer >> 8);
        Assert.AreEqual((0u, 0u, 0u), (cpu.D, cpu.Dbr, cpu.Pbr));
    }

    // extapi16's stack_push and stack_pop, from R47, for a native program with its stack somewhere else. The kernal's own
    // interrupt handler runs on its stack in page 1, in emulation mode, and has to put everything back.
    [TestMethod]
    public async Task NativeProgramWithInterrupts()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16
                .cpu WDC65c816
                .org $810
                stz $01
                jsr $ffde       ; RDTIM, A is the lowest byte
                sta $3000
                clc
                xce
                rep #$30
                tsc
                sta $3002
                ldx #$5000
                lda #1
                jsr $fea8       ; stack_push
                tsc
                sta $3004
                lda #$1234
                ldx #$5678
                ldy #$9abc
                wai
                wai
                wai
                sta $3006
                stx $3008
                sty $300a
                lda #2
                jsr $fea8       ; stack_pop
                tsc
                sta $300c
                sep #$30
                sec
                xce
                jsr $ffde
                sta $3001
                stp").Booted().Run();

        var memory = run.Emulator.Memory.Slice(0x3000, 16).ToArray();
        int Word(int offset) => memory[offset] | memory[offset + 1] << 8;

        Assert.AreEqual(0x01, memory[3], "The stack didn't start in page 1.");
        Assert.AreEqual("5000", $"{Word(4):X4}");
        Assert.AreEqual("1234 5678 9ABC", $"{Word(6):X4} {Word(8):X4} {Word(10):X4}");
        Assert.AreEqual($"{Word(2):X4}", $"{Word(12):X4}", "The stack isn't back where it was.");

        var ticks = (byte)(memory[1] - memory[0]);
        Assert.IsTrue(ticks is 3 or 4, $"There were {ticks} ticks of the clock, not 3.");
    }

    private static void RequiresR49(Emulator emulator)
    {
        if (emulator.RomBank[0x3f80] is < 49 or > 127) // it's negative for one that isn't a release
            Assert.Inconclusive("This needs R49 or later.");
    }

    // extapi's has_machine_property, from R49. Property 0 is a 65816.
    [TestMethod]
    [DataRow(Cpu, true)]
    [DataRow("WDC65c02", false)]
    public async Task HasMachineProperty(string cpu, bool expected)
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16
                .org $810
                stz $01         ; it isn't one of the calls that works from BASIC's bank
                ldx #0
                lda #17
                jsr $feab       ; extapi
                stp").WithCpu(cpu).Booted().Setup(RequiresR49).Run();

        Assert.AreEqual(expected, run.Emulator.Carry);
    }
}
