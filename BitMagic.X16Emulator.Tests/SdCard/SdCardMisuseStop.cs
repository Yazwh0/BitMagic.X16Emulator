using Microsoft.VisualStudio.TestTools.UnitTesting;
using static BitMagic.X16Emulator.Tests.SdCard.SdSpi;

namespace BitMagic.X16Emulator.Tests.SdCard;

// A command other than CMD12 sent while the card is reading a block is rejected and drops the read (SdCardMidReply), a
// bug a program can't see. With SpiMisuseStops set the emulator stops on it, for the debugger (BitMagic #194).
[TestClass]
public class SdCardMisuseStop
{
    private static readonly byte[] Read0 = Command(17, 0);
    private static readonly byte[] Read1 = Command(17, 1);
    private static readonly byte[] Stop = Command(12, 0);

    private const ushort SpiData = 0x9f3e;

    [TestMethod]
    public async Task Cmd17MidBlock_Stops()
    {
        using var card = MakeCard(out _);
        using var emulator = new Emulator { SpiMisuseStops = true };

        await Run(emulator, card, Emulator.EmulatorResult.Breakpoint, Send(Read0), Clock(18), Send(Read1), Clock(32));

        Assert.AreNotEqual(0, (int)(emulator.BreakpointSource & Emulator.BreakpointSourceType.Spi));
        Assert.AreEqual(17, emulator.SpiMisuseCommand);

        // stopped after the write that finished the command: the instruction before the PC is 'sta SPI_DATA'
        var pc = emulator.Pc;
        Assert.AreEqual(0x8d, emulator.Memory[pc - 3], $"PC ${pc:X4}");
        Assert.AreEqual(SpiData, emulator.Memory[pc - 2] | (emulator.Memory[pc - 1] << 8));
    }

    // carrying on from the stop, the card does just what it does when nothing stops
    [TestMethod]
    public async Task Cmd17MidBlock_CarriesOnAsBefore()
    {
        using var card = MakeCard(out _);
        using var emulator = new Emulator { SpiMisuseStops = true };

        await Run(emulator, card, Emulator.EmulatorResult.Breakpoint, Send(Read0), Clock(18), Send(Read1), Clock(32));
        Assert.AreEqual(Emulator.EmulatorResult.DebugOpCode, emulator.EmulateWithTimeout());
        var stopped = emulator.Memory.Slice(Capture, 64).ToArray();

        using var plainCard = MakeCard(out _);
        var plain = await Run(plainCard, Send(Read0), Clock(18), Send(Read1), Clock(32));

        CollectionAssert.AreEqual(plain[..64], stopped);
        Assert.AreEqual(0x04, stopped[31], "R1, illegal command");
    }

    [TestMethod]
    public async Task Cmd12MidBlock_DoesntStop()
    {
        using var card = MakeCard(out _);
        using var emulator = new Emulator { SpiMisuseStops = true };

        // Run fails unless it gets to the STP
        await Run(emulator, card, Emulator.EmulatorResult.DebugOpCode, Send(Read0), Clock(18), Send(Stop), Clock(32));
    }

    [TestMethod]
    public async Task NotAsked_DoesntStop()
    {
        using var card = MakeCard(out _);
        using var emulator = new Emulator();

        await Run(emulator, card, Emulator.EmulatorResult.DebugOpCode, Send(Read0), Clock(18), Send(Read1), Clock(32));
    }

    // after a whole block and its CRC, a new command isn't mid read
    [TestMethod]
    public async Task AfterTheBlock_DoesntStop()
    {
        using var card = MakeCard(out _);
        using var emulator = new Emulator { SpiMisuseStops = true };

        await Run(emulator, card, Emulator.EmulatorResult.DebugOpCode, Send(Read0), Clock(516), Send(Read1), Clock(520));
    }
}
