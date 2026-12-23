using BitMagic.X16Emulator.TestHelper;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

/// <summary>
/// Unused IO addresses read as $00 and ignore writes, as measured on a real X16 ($9F60-$9FDF, by every way of
/// reading, BitMagic #21). It isn't the last value on the bus, $9F, which the official emulator returns.
/// </summary>
[TestClass]
public class UnusedIo
{
    [TestMethod]
    [DataRow("$9f10")]  // the second VIA, which a real X16 has but isn't emulated
    [DataRow("$9f1f")]
    [DataRow("$9f40")]  // the YM's address can only be written
    [DataRow("$9f42")]
    [DataRow("$9f5f")]
    [DataRow("$9f60")]
    [DataRow("$9fbe")]
    [DataRow("$9fe0")]  // the WiFi card, when there isn't one
    [DataRow("$9fe7")]
    [DataRow("$9fff")]
    public async Task Reads_Zero(string address)
    {
        using var emulator = new Emulator();

        await X16TestHelper.Emulate($@"
                .machine CommanderX16R42
                .org $810
                lda {address}
                sta $30
                lda #$12
                sta {address}
                lda {address}
                sta $31
                inc {address}
                lda {address}
                sta $32
                ldx #$ff
                lda {address}-$ff, x
                sta $33
                stp", emulator);

        for (var i = 0x30; i <= 0x33; i++)
            Assert.AreEqual(0, emulator.Memory[i], $"${i:X2}");
    }

    [TestMethod]
    public async Task Whatever_Memory_Is_Filled_With()
    {
        using var emulator = new Emulator();
        emulator.FillMemory(0x55);

        await X16TestHelper.Emulate(@"
                .machine CommanderX16R42
                .org $810
                stp", emulator);

        Assert.AreEqual(0x55, emulator.Memory[0x9eff]);
        for (var i = 0x9f42; i < 0xa000; i++)
            Assert.AreEqual(0, emulator.Memory[i], $"${i:X4}");
    }
}
