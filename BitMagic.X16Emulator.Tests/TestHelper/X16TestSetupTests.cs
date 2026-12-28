using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.TestHelper;

// setting the machine up before a run, the WiFi card, templates from several files, and disposing of a run
[TestClass]
public class X16TestSetupTests
{
    private const string AddThree = /*lang=bmasm*/ @"
                .machine CommanderX16R40
                .org $810
                adc #$03
                stp";

    [TestMethod]
    public async Task Setup_IsThereForTheCode()
    {
        using var run = await X16Test.Code(AddThree).Setup(e =>
        {
            e.A = 2;
            e.Carry = true;
        }).Run();

        run.Emulator.AssertState(0x06, 0x00, 0x00, 0x813, 2);

        // done before the run, so it isn't one of the changes
        run.Compare().Is(Registers.A, 6).Is(CpuFlags.Carry, false).IgnoreVera().IgnoreVia().AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task Setup_InOrder()
    {
        using var run = await X16Test.Code(AddThree).Setup(e => e.A = 2).Setup(e => e.A *= 4).Run();

        Assert.AreEqual(11, run.Emulator.A);
    }

    [TestMethod]
    public async Task Setup_AfterTheStateAndData_BeforeTheCode()
    {
        using var first = await X16Test.Code(AddThree).Run();
        Assert.AreEqual(3, first.Emulator.A);

        byte loaded = 0;
        using var run = await X16Test.From(first.SaveState())
            .WithCode(AddThree)
            .Load([0x55], MemoryAreas.Ram, 0x9000)
            .Setup(e =>
            {
                Assert.AreEqual(3, e.A);
                loaded = e.Memory[0x9000];
                e.Memory[0x811] = 0x77; // the code goes over this
            })
            .Run();

        Assert.AreEqual(0x55, loaded);
        Assert.AreEqual(6, run.Emulator.A);
    }

    [TestMethod]
    public async Task Setup_CanTurnOffStoppingOnBrk()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                brk
                .org $900
                lda #7
                stp")
            .Setup(e =>
            {
                e.Brk_Causes_Stop = false;
                e.RomBank[0x3ffe] = 0x00;
                e.RomBank[0x3fff] = 0x09;
            })
            .Run();

        Assert.AreEqual(7, run.Emulator.A);
    }

    [TestMethod]
    public async Task Setup_FailureGetsOut()
    {
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() =>
            X16Test.Code(AddThree).Setup(_ => throw new InvalidOperationException()).Run());
    }

    private const string Echo = /*lang=bmasm*/ @"
                .machine CommanderX16R40
                .org $810
                lda #1
                sta $9fe2       ; FIFO on
                nop
                nop
                nop
                lda $9fe0
                sta $9fe0
                nop
                nop
                nop
                nop
                stp";

    [TestMethod]
    public async Task Wifi_TalksToTheModem()
    {
        var modem = new MockZiModemHost();
        modem.EnqueueInbound(0x41);

        using var run = await X16Test.Code(Echo).Wifi(modem).Setup(e => e.Uart.FifoEnabled = true).Run();

        Assert.IsTrue(run.Emulator.EnableWifi);
        Assert.AreEqual(0x41, run.Emulator.A);
    }

    [TestMethod]
    public async Task Wifi_FromAState()
    {
        using var first = await X16Test.Code(AddThree).Run();

        var modem = new MockZiModemHost();
        modem.EnqueueInbound(0x41);

        using var run = await X16Test.From(first.SaveState()).WithCode(Echo).Wifi(modem).Setup(e => e.Uart.FifoEnabled = true).Run();

        Assert.AreEqual(0x41, run.Emulator.A);
    }

    [TestMethod]
    public async Task Wifi_OffUnlessAsked()
    {
        using var run = await X16Test.Code(AddThree).Run();

        Assert.IsFalse(run.Emulator.EnableWifi);
    }

    private static readonly Dictionary<string, string> Files = new()
    {
        ["main.bmasm"] = "import Lib=\"lib.bmasm\";\n.machine CommanderX16R40\n.org $810\n    jsr get\n    stp\n",
        ["lib.bmasm"] = "file library code\n.proc get\n    lda #$42\n    rts\n.endproc\n"
    };

    [TestMethod]
    public async Task TemplateFiles_ImportEachOther()
    {
        using var run = await X16Test.TemplateFiles(Files).Run();

        Assert.AreEqual(0x42, run.Emulator.A);
        Assert.IsTrue(run.Address("get") > 0x810);
        StringAssert.Contains(run.Template!.Source.Code, ".proc get");
    }

    [TestMethod]
    public async Task TemplateFiles_WithSetup()
    {
        using var run = await X16Test.TemplateFiles(Files).Setup(e => e.X = 9).Run();

        Assert.AreEqual(9, run.Emulator.X);
    }

    [TestMethod]
    public void TemplateFiles_MainHasToBeThere()
    {
        Assert.ThrowsExactly<ArgumentException>(() => X16Test.TemplateFiles(Files, "other.bmasm"));
    }

    [TestMethod]
    public async Task Template_OnlyWhenUsed()
    {
        using var plain = await X16Test.Code(AddThree).Run();
        Assert.IsNull(plain.Template);

        using var template = await X16Test.Template(AddThree).Run();
        Assert.IsNotNull(template.Template);
    }

    [TestMethod]
    public async Task RunInAnEmulator_CarriesOnFromHowItIs()
    {
        using var emulator = new Emulator { A = 1 };

        using (var first = await X16Test.Code(AddThree).Run(emulator))
            Assert.AreSame(emulator, first.Emulator);

        Assert.AreEqual(4, emulator.A); // the run doesn't dispose of it

        using var second = await X16Test.Code(AddThree).Setup(e => e.A *= 2).Run(emulator);
        Assert.AreEqual(11, emulator.A);
    }

    [TestMethod]
    public async Task RunInAnEmulator_CantAddWifi()
    {
        using var emulator = new Emulator();

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => X16Test.Code(AddThree).Wifi().Run(emulator));
    }

    [TestMethod]
    public async Task Dispose_MoreThanOnce()
    {
        var run = await X16Test.Code(AddThree).Run();

        run.Dispose();
        run.Dispose();
    }
}
