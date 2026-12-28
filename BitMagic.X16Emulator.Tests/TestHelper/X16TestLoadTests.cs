using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.TestHelper;

[TestClass]
public class X16TestLoadTests
{
    [TestMethod]
    public async Task Load_Ram()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda $9001
                stp").Load([1, 2, 3], MemoryAreas.Ram, 0x9000).Run();

        Assert.AreEqual(2, run.Emulator.A);
    }

    [TestMethod]
    public async Task Load_BankedRam_IntoNextBank()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #4
                sta RAM_BANK
                ldx $bfff
                lda #5
                sta RAM_BANK
                lda $a000
                stp").Load([0x11, 0x22], MemoryAreas.BankedRam, 0x04bfff).Run();

        Assert.AreEqual(0x11, run.Emulator.X);
        Assert.AreEqual(0x22, run.Emulator.A);
    }

    [TestMethod]
    public async Task Load_BankedRam_BadAddressFails()
    {
        var e = await Assert.ThrowsExactlyAsync<AssertFailedException>(() =>
            X16Test.Code(".machine CommanderX16R40\n.org $810\nstp").Load([1], MemoryAreas.BankedRam, 0x019000).Run());

        StringAssert.Contains(e.Message, "$A000-$BFFF");
    }

    [TestMethod]
    public async Task Load_Vram()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stz CTRL
                lda #$00
                sta ADDRx_L
                lda #$20
                sta ADDRx_M
                lda #$01
                sta ADDRx_H
                lda DATA0
                stp").Load([0x5a], MemoryAreas.Vram, 0x12000).Run();

        Assert.AreEqual(0x5a, run.Emulator.A);
    }

    [TestMethod]
    public async Task Load_Prg()
    {
        var file = Path.Combine(Path.GetTempPath(), "BitMagic.Tests", Guid.NewGuid().ToString("N") + ".prg");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllBytes(file, [0x00, 0x40, 0xaa, 0xbb]); // $4000

        try
        {
            using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda $4001
                stp").LoadPrg(file).Run();

            Assert.AreEqual(0xbb, run.Emulator.A);
            Assert.AreEqual(0xaa, run.Emulator.Memory[0x4000]);
        }
        finally
        {
            File.Delete(file);
        }
    }

    // needs a ROM, inconclusive without one
    [TestMethod]
    public async Task SdCard_KernalLoad()
    {
        var data = Enumerable.Range(0, 300).Select(i => (byte)(i * 7)).ToArray();

        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #8          ; name length
                ldx #<name
                ldy #>name
                jsr $ffbd       ; SETNAM
                lda #1
                ldx #8          ; the SD card
                ldy #2          ; headerless, to the address given
                jsr $ffba       ; SETLFS
                lda #0          ; load, not verify
                ldx #<$9000
                ldy #>$9000
                jsr $ffd5       ; LOAD
                lda #0
                rol             ; carry set if it failed
                sta failed
                stp
.failed:
                .byte $ff
.name:
                .byte $44, $41, $54, $41, $2e, $42, $49, $4e   ; DATA.BIN").Booted().SdCardFile("DATA.BIN", data).Run();

        Assert.AreEqual(0, run.Byte("failed"), "LOAD failed.");
        CollectionAssert.AreEqual(data, run.Emulator.Memory.Slice(0x9000, data.Length).ToArray());
    }

    [TestMethod]
    public async Task SdCard_KernalLoad_FromFolder()
    {
        var folder = Path.Combine(Path.GetTempPath(), "BitMagic.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(folder, "LEVELS"));
        File.WriteAllBytes(Path.Combine(folder, "LEVELS", "L1.BIN"), [0x31, 0x32, 0x33]);

        try
        {
            using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #13
                ldx #<name
                ldy #>name
                jsr $ffbd       ; SETNAM
                lda #1
                ldx #8
                ldy #2
                jsr $ffba       ; SETLFS
                lda #0
                ldx #<$9000
                ldy #>$9000
                jsr $ffd5       ; LOAD
                stp
.name:
                .byte $4c, $45, $56, $45, $4c, $53, $2f, $4c, $31, $2e, $42, $49, $4e   ; LEVELS/L1.BIN").Booted().SdCardFolder(folder).Run();

            Assert.IsFalse(run.Emulator.Carry, "LOAD failed.");
            Assert.AreEqual(0x32, run.Emulator.Memory[0x9001]);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }
}

[TestClass]
public class X16TestRunTests
{
    private const string Loop = /*lang=bmasm*/ @"
                .machine CommanderX16R40
                .org $810
                ldx #0
.loop:
                inx
                cpx #5
                bne loop
.done:
                nop
                stp";

    [TestMethod]
    public async Task RunTo_Name()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp" + Loop.Replace(".machine CommanderX16R40", "").Replace(".org $810", "")).Run();

        run.RunTo("done");

        Assert.AreEqual(run.Address("done"), run.Emulator.Pc);
        Assert.AreEqual(5, run.Emulator.X);

        run.Compare().Is(Registers.X, 5).CanChange(CpuFlags.Carry).IgnoreNumericCpuFlags().IgnoreVera().IgnoreVia().AssertNoOtherChanges();

        run.Run(); // the breakpoint has gone, on to the stp
        Assert.AreEqual(run.Address("done") + 2, run.Emulator.Pc);
    }

    [TestMethod]
    public async Task RunTo_StpFirstFails()
    {
        using var run = await X16Test.Code(Loop).Run();

        var e = Assert.ThrowsExactly<AssertFailedException>(() => run.RunTo("loop"));
        StringAssert.Contains(e.Message, "before getting to 'loop'");
    }

    // needs a ROM: the kernal's interrupt wakes the wai each frame
    [TestMethod]
    public async Task RunFrames_CarriesOnTheProgram()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
.loop:
                wai
                inc count
                bra loop
.count:
                .byte 0").Booted().Run();

        var frame = run.Emulator.Vera.Frame_Count;
        run.RunFrames(10);

        Assert.AreEqual(frame + 10, run.Emulator.Vera.Frame_Count);
        Assert.IsTrue(run.Byte("count") >= 9 && run.Byte("count") <= 10, $"count is {run.Byte("count")}");

        run.RunFrames(5);
        Assert.IsTrue(run.Byte("count") >= 14 && run.Byte("count") <= 15, $"count is {run.Byte("count")}");
    }
}
