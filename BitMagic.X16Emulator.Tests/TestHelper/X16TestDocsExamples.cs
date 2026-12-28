using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.TestHelper;

// the examples on bitmagic.org/unittesting, so they're known to work
[TestClass]
public class X16TestDocsExamples
{
    private const string AddsTenCode = /*lang=bmasm*/ """
        .machine CommanderX16R40
        .org $810
            lda #5
            clc
            adc #10
            sta total
            stp
        .total:
            .byte 0
        """;

    [TestMethod]
    public async Task AddsTen()
    {
        using var run = await X16Test.Code(AddsTenCode).Run();

        Assert.AreEqual(15, run.Byte("total"));

        run.Compare()
            .Is("total", 15)
            .Is(Registers.A, 15)
            .Flags()
            .StoppedAt(0x819, cycles: 10)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Damage_StopsAtZero()
    {
        using var run = await X16Test.Code("""
            .machine CommanderX16R40
            .org $810
                lda $30         ; health
                sec
                sbc $31         ; damage
                bcs store
                lda #0
            .store:
                sta $30
                stp
            """)
            .Setup(e =>
            {
                e.Memory[0x30] = 5;
                e.Memory[0x31] = 8;
            })
            .Run();

        Assert.AreEqual(0, run.Emulator.Memory[0x30]);
    }

    [TestMethod]
    public async Task SameMachine()
    {
        using var run = await X16Test.Code("""
            .machine CommanderX16R40
            .org $810
                lda #5
                sta $30
                stp
            """).Run();

        var second = await X16Test.Code("""
            .machine CommanderX16R40
            .org $810
                inc $30
                stp
            """).Run(run.Emulator);

        Assert.AreEqual(6, run.Emulator.Memory[0x30]);
        second.Compare().Is(MemoryAreas.Ram, 0x30, 6).AssertNoOtherChangesExceptIo();
    }

    // the I/O registers can be checked strictly from a stp on, when VERA's have been filled in
    [TestMethod]
    public async Task StrictIo()
    {
        using var run = await X16Test.Code("""
            .machine CommanderX16R40
            .org $810
                stp
                lda #$20
                sta ADDRx_H
                stp
            """).Run();

        run.Run().Compare()
            .Is(Registers.A, 0x20)
            .Flags()
            .Data0(0x00000, step: 2)
            .IgnoreVia()
            .AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task WifiReply()
    {
        var modem = new MockZiModemHost();
        modem.EnqueueInbound("OK\r\n"u8.ToArray());

        using var run = await X16Test.Code("""
            .machine CommanderX16R40
            .org $810
                lda #1
                sta $9fe2       ; FIFO on
                ldx #0
            .send:
                lda command, x
                sta $9fe0
                inx
                cpx #5
                bne send
                ldx #0
            .wait:
                lda $9fe5       ; is there a byte?
                and #1
                beq wait
                lda $9fe0
                sta reply, x
                inx
                cpx #4
                bne wait
            .sent:
                lda $9fe5       ; has it all gone?
                and #$40
                beq sent
                stp
            .command:
                .byte $41, $54, $49, $0d, $0a    ; ATI
            .reply:
                .byte 0, 0, 0, 0
            """).Wifi(modem).Run();

        CollectionAssert.AreEqual("ATI\r\n"u8.ToArray(), modem.SentBytes.ToArray());
        Assert.AreEqual((byte)'O', run.Byte("reply"));
    }

    [TestMethod]
    public async Task Chrout()
    {
        using var run = await X16Test.Code("""
            .machine CommanderX16R40
            .org $810
                lda #'A'
                jsr CHROUT
                stp
            """).Booted().Run();

        var screen = run.Emulator.Vera.Vram.Slice(0x1b000, 0x4000).ToArray();
        Assert.IsTrue(screen.Where((_, i) => i % 2 == 0).Contains((byte)0x01), "No A on the screen.");
    }

    [TestMethod]
    public async Task BootedSetup()
    {
        const string Setup = /*lang=bmasm*/ """
            .machine CommanderX16R40
            .org $810
                lda #$0e        ; lower case
                jsr CHROUT
                stp
            """;

        using var run = await X16Test.Code("""
            .machine CommanderX16R40
            .org $810
                lda #'a'
                jsr CHROUT
                stp
            """).Booted(Setup).Run();

        Assert.IsFalse(run.Emulator.Carry);
    }

    [TestMethod]
    public async Task TemplateImport()
    {
        var folder = Path.Combine(Path.GetTempPath(), "BitMagic.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var maths = Path.Combine(folder, "maths.bmasm");
        File.WriteAllText(maths, /*lang=bmasm*/"""
            file library

            section code
            .scope maths
                .proc double
                    asl
                    rts
                .endproc
            .endscope
            """);

        try
        {
            using var run = await X16Test.Template($$"""
                import Maths="{{maths}}";
                .machine CommanderX16R40
                .org $810
                    lda #@(6 * 7)
                    jsr maths:double
                    stp
                place code
                """).Run();

            Assert.AreEqual(84, run.Emulator.A);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }
}
