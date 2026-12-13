using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.VeraFlash;

// VERA's SPI flash (a W25Q16), driven from 6502 code with JP1 closed, as a flash tool does. A test is a list of
// steps: each sends a command with the flash selected, then deselects it. Every byte the flash sends back is kept,
// in order, from Capture.
[TestClass]
public class VeraFlashTests
{
    private const int Capture = 0x4000;

    // a step: select, send these bytes keeping each reply, deselect
    private static string Command(params int[] bytes) =>
        "lda #1\n sta SPI_CTRL\n" +
        string.Concat(bytes.Select(b => $"lda #${b:X2}\n jsr exchange\n")) +
        "stz SPI_CTRL\n";

    // a step: select, send these bytes, then read count more with auto transmit on, deselect
    private static string AutoRead(int[] bytes, int count) =>
        "lda #1\n sta SPI_CTRL\n" +
        string.Concat(bytes.Select(b => $"lda #${b:X2}\n jsr exchange\n")) +
        "lda #5\n sta SPI_CTRL\n" +
        string.Concat(Enumerable.Range(0, count).Select(_ => "lda SPI_DATA\n jsr store\n")) +
        "stz SPI_CTRL\n";

    private static int[] Read(int address, int count) =>
        [0x03, (address >> 16) & 0xff, (address >> 8) & 0xff, address & 0xff, .. Enumerable.Repeat(0xff, count)];

    private static int[] Program(int address, params int[] data) =>
        [0x02, (address >> 16) & 0xff, (address >> 8) & 0xff, address & 0xff, .. data];

    private static int[] Erase(int command, int address) =>
        [command, (address >> 16) & 0xff, (address >> 8) & 0xff, address & 0xff];

    private const int WriteEnable = 0x06;
    private const int Sector = 0x20;
    private const int Block = 0xd8;

    private static async Task<byte[]> Run(Emulator emulator, params string[] steps)
    {
        await X16TestHelper.Emulate($@"
                .machine CommanderX16R40
                .org $810
                    sei
                    lda #<${Capture:X4}
                    sta $22
                    lda #>${Capture:X4}
                    sta $23
                    {string.Join("\n", steps)}
                    stp

                ; sends A, keeps what came back
                .proc exchange
                    sta SPI_DATA
                    lda SPI_DATA
                    jmp store
                .endproc

                ; stores A at ($22) and moves it on
                .proc store
                    ldy #0
                    sta ($22), y
                    inc $22
                    bne done
                    inc $23
                .done:
                    rts
                .endproc",
                emulator);

        return emulator.Memory.Slice(Capture, 0x400).ToArray();
    }

    private static Emulator Closed()
    {
        var emulator = new Emulator();
        emulator.VeraFlashJp1 = true;
        return emulator;
    }

    [TestMethod]
    public async Task ReadsId()
    {
        using var emulator = Closed();

        var reply = await Run(emulator, Command(0x9f, 0, 0, 0));

        CollectionAssert.AreEqual(new byte[] { 0xff, 0xef, 0x40, 0x15 }, reply[..4]);
    }

    [TestMethod]
    public async Task Jp1OpenDoesntReachTheFlash()
    {
        using var emulator = new Emulator();

        var reply = await Run(emulator, Command(0x9f, 0, 0, 0));

        CollectionAssert.AreNotEqual(new byte[] { 0xef, 0x40, 0x15 }, reply[1..4]);
    }

    [TestMethod]
    public void StartsErased()
    {
        using var emulator = Closed();

        Assert.IsTrue(emulator.VeraFlash.ToArray().All(i => i == 0xff));
        Assert.IsFalse(emulator.VeraFlashWritten);
    }

    [TestMethod]
    public async Task ReadsData()
    {
        using var emulator = Closed();
        for (var i = 0; i < 16; i++)
            emulator.VeraFlash[0x020000 + i] = (byte)(i * 3 + 1);

        var reply = await Run(emulator, Command(Read(0x020000, 16)));

        CollectionAssert.AreEqual(Enumerable.Range(0, 16).Select(i => (byte)(i * 3 + 1)).ToArray(), reply[4..20]);
    }

    [TestMethod]
    public async Task FastReadHasADummyByte()
    {
        using var emulator = Closed();
        emulator.VeraFlash[0x000100] = 0x12;
        emulator.VeraFlash[0x000101] = 0x34;

        var reply = await Run(emulator, Command(0x0b, 0x00, 0x01, 0x00, 0xff, 0xff, 0xff));

        CollectionAssert.AreEqual(new byte[] { 0x12, 0x34 }, reply[5..7]);
    }

    [TestMethod]
    public async Task AutoTransmitReads()
    {
        using var emulator = Closed();
        for (var i = 0; i < 8; i++)
            emulator.VeraFlash[0x040000 + i] = (byte)(0xa0 + i);

        var reply = await Run(emulator, AutoRead([0x03, 0x04, 0x00, 0x00], 9));

        // the first read is the reply to the last address byte; each read starts the next transfer
        CollectionAssert.AreEqual(Enumerable.Range(0, 8).Select(i => (byte)(0xa0 + i)).ToArray(), reply[5..13]);
    }

    [TestMethod]
    public async Task ProgramNeedsWriteEnable()
    {
        using var emulator = Closed();

        await Run(emulator, Command(Program(0x040000, 0x12)));

        Assert.AreEqual(0xff, emulator.VeraFlash[0x040000]);
        Assert.IsFalse(emulator.VeraFlashWritten);
    }

    [TestMethod]
    public async Task ProgramOnlyClearsBits()
    {
        using var emulator = Closed();
        emulator.VeraFlash[0x040000] = 0xf0;

        await Run(emulator, Command(WriteEnable), Command(Program(0x040000, 0x3c, 0x5a)));

        Assert.AreEqual(0x30, emulator.VeraFlash[0x040000]);
        Assert.AreEqual(0x5a, emulator.VeraFlash[0x040001]);
        Assert.IsTrue(emulator.VeraFlashWritten);
    }

    [TestMethod]
    public async Task ProgramWrapsInItsPage()
    {
        using var emulator = Closed();

        await Run(emulator, Command(WriteEnable), Command(Program(0x0400ff, 0x11, 0x22)));

        Assert.AreEqual(0x11, emulator.VeraFlash[0x0400ff]);
        Assert.AreEqual(0x22, emulator.VeraFlash[0x040000]);
        Assert.AreEqual(0xff, emulator.VeraFlash[0x040100]);
    }

    [TestMethod]
    public async Task ProgramClearsWriteEnable()
    {
        using var emulator = Closed();

        var reply = await Run(emulator,
            Command(WriteEnable), Command(0x05, 0xff),
            Command(Program(0x040000, 0x00)), Command(0x05, 0xff),
            Command(Program(0x040001, 0x00)));

        // replies: 06, then 05 and the status, then the five bytes of the program, then 05 and the status
        Assert.AreEqual(0x02, reply[2], "status after write enable");
        Assert.AreEqual(0x00, reply[9], "status after programming");
        Assert.AreEqual(0xff, emulator.VeraFlash[0x040001], "a second program without write enable");
    }

    [TestMethod]
    public async Task SectorErase()
    {
        using var emulator = Closed();
        emulator.VeraFlash[0x010000..0x020000].Fill(0);

        await Run(emulator, Command(WriteEnable), Command(Erase(Sector, 0x012345)));

        Assert.AreEqual(0x00, emulator.VeraFlash[0x011fff]);
        Assert.IsTrue(emulator.VeraFlash[0x012000..0x013000].ToArray().All(i => i == 0xff));
        Assert.AreEqual(0x00, emulator.VeraFlash[0x013000]);
    }

    [TestMethod]
    public async Task BlockErase()
    {
        using var emulator = Closed();
        emulator.VeraFlash[0x020000..0x050000].Fill(0);

        await Run(emulator, Command(WriteEnable), Command(Erase(Block, 0x034567)));

        Assert.AreEqual(0x00, emulator.VeraFlash[0x02ffff]);
        Assert.IsTrue(emulator.VeraFlash[0x030000..0x040000].ToArray().All(i => i == 0xff));
        Assert.AreEqual(0x00, emulator.VeraFlash[0x040000]);
    }

    [TestMethod]
    public async Task EraseNeedsWriteEnableAndTheWholeAddress()
    {
        using var emulator = Closed();
        emulator.VeraFlash[0x000000..0x020000].Fill(0);

        await Run(emulator,
            Command(Erase(Sector, 0x000000)),
            Command(WriteEnable), Command(Sector, 0x01, 0x00));

        Assert.IsTrue(emulator.VeraFlash[0x000000..0x020000].ToArray().All(i => i == 0x00));
        Assert.IsFalse(emulator.VeraFlashWritten);
    }

    [TestMethod]
    public async Task Jp1OpenLeavesTheFlashAlone()
    {
        using var emulator = new Emulator();
        emulator.VeraFlash[0x000000..0x001000].Fill(0);

        await Run(emulator, Command(WriteEnable), Command(Erase(Sector, 0x000000)));

        Assert.IsTrue(emulator.VeraFlash[0x000000..0x001000].ToArray().All(i => i == 0x00));
    }

    [TestMethod]
    public void LoadsAndSaves()
    {
        using var emulator = new Emulator();
        var input = Path.GetTempFileName();
        var output = Path.GetTempFileName();
        try
        {
            File.WriteAllBytes(input, [0x7e, 0xaa, 0x99, 0x7e]);
            emulator.LoadVeraFlash(input);

            Assert.AreEqual(0x7e, emulator.VeraFlash[0]);
            Assert.AreEqual(0xff, emulator.VeraFlash[4]);

            emulator.SaveVeraFlash(output);
            var saved = File.ReadAllBytes(output);
            Assert.AreEqual(Emulator.VeraFlashSize, saved.Length);
            CollectionAssert.AreEqual(new byte[] { 0x7e, 0xaa, 0x99, 0x7e, 0xff }, saved[..5]);
        }
        finally
        {
            File.Delete(input);
            File.Delete(output);
        }
    }
}
