using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.TestHelper;

// these need a ROM, and are inconclusive without one (X16E --fetch-rom)
[TestClass]
public class X16TestBootTests
{
    [TestMethod]
    public async Task Booted_Chrout()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ldx #0
.loop:
                lda message, x
                beq done
                jsr $ffd2       ; CHROUT
                inx
                bra loop
.done:
                stp
.message:
                .byte $48, $45, $4c, $4c, $4f, $21, 0   ; HELLO!").Booted().Run();

        // the screen is characters and colours, from $1B000. HELLO! in screen codes.
        var screen = run.Emulator.Vera.Vram.Slice(0x1b000, 0x4000).ToArray();
        var hello = new byte[] { 0x08, 0x05, 0x0c, 0x0c, 0x0f, 0x21 };

        var found = Enumerable.Range(0, screen.Length - hello.Length * 2)
            .Any(i => hello.Select((c, j) => screen[i + j * 2] == c).All(m => m));

        Assert.IsTrue(found, "HELLO! isn't on the screen.");
    }

    [TestMethod]
    public async Task Booted_KernalCallWithResult()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #<$9000
                sta $02         ; r0, the address
                lda #>$9000
                sta $03
                lda #16
                sta $04         ; r1, how many
                stz $05
                lda #$55
                jsr $fee4       ; MEMORY_FILL
                stp").Booted().Run();

        for (var i = 0; i < 16; i++)
            Assert.AreEqual(0x55, run.Emulator.Memory[0x9000 + i], $"${0x9000 + i:X4}");

        Assert.AreEqual(0x00, run.Emulator.Memory[0x9010]);
    }

    [TestMethod]
    public async Task Booted_JiffyClockTicks()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jsr $ffde       ; RDTIM, A is the lowest byte
                sta first
                ldx #3
.wait:
                wai
                dex
                bne wait
                jsr $ffde
                sta second
                stp
.first:
                .byte 0
.second:
                .byte 0").Booted().Run();

        var ticks = (byte)(run.Byte("second") - run.Byte("first"));
        Assert.IsTrue(ticks >= 1 && ticks <= 3, $"The jiffy clock moved {ticks}.");
    }

    [TestMethod]
    public async Task Booted_SetupCode_CarriesOn()
    {
        var setup = /*lang=bmasm*/ @"
                .machine CommanderX16R40
                .org $810
                lda #$77
                sta $9000
                stp
                inc $9000
                stp";

        using var run = await X16Test.Boot(setup).Run();

        Assert.AreEqual(0x78, run.Emulator.Memory[0x9000]);
        run.Compare().Is(MemoryAreas.Ram, 0x9000, 0x78);
    }

    [TestMethod]
    public async Task Booted_SetupCode_ThenTestCode()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda $9000
                sta copy
                stp
.copy:
                .byte 0").Booted(@"
                .machine CommanderX16R40
                .org $810
                lda #$99
                sta $9000
                stp").Run();

        Assert.AreEqual(0x99, run.Byte("copy"));
    }

    [TestMethod]
    public async Task Booted_Cached()
    {
        var folder = Path.Combine(Path.GetTempPath(), "BitMagic.Tests", Guid.NewGuid().ToString("N"));
        var previous = X16TestBoot.CacheFolder;
        X16TestBoot.CacheFolder = folder;

        // a program no other test boots, so it's booted here rather than found
        var setup = /*lang=bmasm*/ $@"
                .machine CommanderX16R40
                .org $810
                lda #${Random.Shared.Next(256):X2}
                sta $9000
                stp";

        try
        {
            await X16Test.Boot(setup).WithCode(".machine CommanderX16R40\n.org $810\nstp").Run();

            var files = Directory.GetFiles(folder, "boot-*.x16snap");
            Assert.AreEqual(1, files.Length);

            // and it's a snapshot the debugger can load
            using var run = await X16Test.FromSnapshot(files[0]).WithCode(".machine CommanderX16R40\n.org $810\nlda $9000\nstp").Run();
            Assert.AreEqual(run.Emulator.Memory[0x9000], run.Emulator.A);
        }
        finally
        {
            X16TestBoot.CacheFolder = previous;
            if (Directory.Exists(folder))
                Directory.Delete(folder, true);
        }
    }

    [TestMethod]
    public async Task Booted_MissingRomFails()
    {
        var e = await Assert.ThrowsExactlyAsync<AssertFailedException>(() =>
            X16Test.Code(".machine CommanderX16R40\n.org $810\nstp").Booted().WithRom(@"C:\nowhere\rom.bin").Run());

        StringAssert.Contains(e.Message, "not found");
    }
}
