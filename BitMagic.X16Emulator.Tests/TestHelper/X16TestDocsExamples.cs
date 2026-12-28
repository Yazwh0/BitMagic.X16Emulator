using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.TestHelper;

// the examples on bitmagic.org/unittesting, so they're known to work
[TestClass]
public class X16TestDocsExamples
{
    private const string AddsTenCode = """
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
            .IgnoreNumericCpuFlags()
            .IgnoreVera().IgnoreVia()
            .AssertNoOtherChanges();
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
        const string Setup = """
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
        File.WriteAllText(maths, """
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
