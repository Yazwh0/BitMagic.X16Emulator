using Microsoft.VisualStudio.TestTools.UnitTesting;
using static BitMagic.X16Emulator.SmcBuffer;

namespace BitMagic.X16Emulator.Tests.Smc;

// The SMC sets a wheel mouse to id 4 (setup_mouse.cpp in x16-smc), so packets are 4 bytes with the wheel in the low
// nibble of the 4th byte and buttons 4 and 5 in bits 4 and 5. $22 reads the id, $20 sets it to 0, 3 or 4.
[TestClass]
public class Mouse
{
    private static async Task Run(Emulator emulator, string code)
    {
        await X16Test.Code($@"
            .machine CommanderX16R42
            .org $810
                {code}
                stp
            {Rtc.I2c}").Run(emulator);
    }

    // reads a packet with $21 as the kernal does, into $1000
    private static Task ReadPacket(Emulator emulator, int length) => Run(emulator, /*lang=bmasm*/ $@"
                ldx #$42
                ldy #$21
                jsr read_first_byte
                sta $1000
                {string.Join("\n", Enumerable.Range(1, length - 1).Select(i => $"jsr read_next_byte\n sta $1000 + {i}"))}
                jsr read_stop");

    private static byte[] Buffer(Emulator emulator) =>
        Enumerable.Range(0, (int)emulator.Mouse_WritePosition).Select(i => emulator.MouseBuffer[i]).ToArray();

    [TestMethod]
    public async Task Id_IsWheelMouse()
    {
        using var emulator = new Emulator();

        await Run(emulator, /*lang=bmasm*/ @"
                ldx #$42
                ldy #$22
                jsr read_byte
                sta $1000");

        Assert.AreEqual(0x04, emulator.Memory[0x1000]);
    }

    [TestMethod]
    public async Task Packet_HasWheel()
    {
        using var emulator = new Emulator();
        emulator.SmcBuffer.PushMouse(5, 3, MouseButtons.Left, 2);

        await ReadPacket(emulator, 4);

        // down is negative in ps/2, so -3 with the y sign bit
        Assert.AreEqual("2905FD02", Convert.ToHexString(emulator.Memory.Slice(0x1000, 4).ToArray()));
    }

    [TestMethod]
    [DataRow(-1, MouseButtons.None, 0x0f)]
    [DataRow(1, MouseButtons.Button4, 0x11)]
    [DataRow(0, MouseButtons.Button5, 0x20)]
    public void FourthByte(int wheel, MouseButtons buttons, int expected)
    {
        using var emulator = new Emulator();
        emulator.SmcBuffer.PushMouse(0, 0, buttons, wheel);

        var buffer = Buffer(emulator);
        Assert.AreEqual(4, buffer.Length);
        Assert.AreEqual(expected, buffer[3]);
        Assert.AreEqual(0x08, buffer[0], "buttons 4 and 5 aren't in the first byte");
    }

    // 4 bits of wheel, so more is split over packets
    [TestMethod]
    public void Wheel_SplitOverPackets()
    {
        using var emulator = new Emulator();
        emulator.SmcBuffer.PushMouse(0, 0, MouseButtons.None, 10);

        Assert.AreEqual("080000070800000" + "3", Convert.ToHexString(Buffer(emulator)));
    }

    // the remainder of a big move keeps its direction
    [TestMethod]
    public void BigMove_SplitKeepsDirection()
    {
        using var emulator = new Emulator();
        emulator.SmcBuffer.PushMouse(0, 300, MouseButtons.None);

        // down 300 is -300 in ps/2: -256 then -44, both with the y sign bit
        Assert.AreEqual("28000000" + "2800D400", Convert.ToHexString(Buffer(emulator)));
    }

    [TestMethod]
    public void Id0_ThreeBytePackets()
    {
        using var emulator = new Emulator();
        emulator.MouseId = 0;
        emulator.SmcBuffer.PushMouse(1, 0, MouseButtons.Button4, 3);

        Assert.AreEqual("080100", Convert.ToHexString(Buffer(emulator)));
    }

    [TestMethod]
    [DataRow(0, 0)]
    [DataRow(3, 3)]
    [DataRow(5, 4)]     // not a valid id, ignored
    public async Task SetId(int id, int expected)
    {
        using var emulator = new Emulator();

        await Run(emulator, /*lang=bmasm*/ $@"
                lda #{id}
                ldx #$42
                ldy #$20
                jsr write_byte
                ldx #$42
                ldy #$22
                jsr read_byte
                sta $1000");

        Assert.AreEqual(expected, emulator.Memory[0x1000]);
        Assert.AreEqual((byte)expected, emulator.MouseId);
    }
}
