using BitMagic.X16Emulator.Snapshot;

namespace BitMagic.X16Emulator.Tests.Opcodes65816;

// Between registers. How much is copied is down to the size of the one it's going to, and the system ones (D and SP) are
// always 16 bit.
[TestClass]
public class RegisterTransfers
{
    [TestMethod]
    // X and Y take all of A if they're 16 bit, whatever size it is
    [DataRow(0xaa, "tax", Mode.Emulation, Registers.A, 0x1280, Registers.X, 0x34, 0x80, "N")]
    [DataRow(0xaa, "tax", Mode.A8X16, Registers.A, 0x1280, Registers.X, 0x5678, 0x1280, "")]
    [DataRow(0xaa, "tax", Mode.A16X8, Registers.A, 0x1200, Registers.X, 0x34, 0x00, "Z")]
    [DataRow(0xaa, "tax", Mode.A16X16, Registers.A, 0x8000, Registers.X, 0x5678, 0x8000, "N")]
    [DataRow(0xa8, "tay", Mode.Emulation, Registers.A, 0x1280, Registers.Y, 0x34, 0x80, "N")]
    [DataRow(0xa8, "tay", Mode.A8X16, Registers.A, 0x1280, Registers.Y, 0x5678, 0x1280, "")]
    [DataRow(0xa8, "tay", Mode.A16X8, Registers.A, 0x1200, Registers.Y, 0x34, 0x00, "Z")]
    [DataRow(0xa8, "tay", Mode.A16X16, Registers.A, 0x8000, Registers.Y, 0x5678, 0x8000, "N")]
    // the high half of A is left alone if it's 8 bit
    [DataRow(0x8a, "txa", Mode.Emulation, Registers.X, 0x00, Registers.A, 0x5678, 0x5600, "Z")]
    [DataRow(0x8a, "txa", Mode.A8X16, Registers.X, 0x1280, Registers.A, 0x5678, 0x5680, "N")]
    [DataRow(0x8a, "txa", Mode.A16X8, Registers.X, 0x80, Registers.A, 0x5678, 0x0080, "")]
    [DataRow(0x8a, "txa", Mode.A16X16, Registers.X, 0x8000, Registers.A, 0x5678, 0x8000, "N")]
    [DataRow(0x98, "tya", Mode.Emulation, Registers.Y, 0x00, Registers.A, 0x5678, 0x5600, "Z")]
    [DataRow(0x98, "tya", Mode.A8X16, Registers.Y, 0x1280, Registers.A, 0x5678, 0x5680, "N")]
    [DataRow(0x98, "tya", Mode.A16X8, Registers.Y, 0x80, Registers.A, 0x5678, 0x0080, "")]
    [DataRow(0x98, "tya", Mode.A16X16, Registers.Y, 0x8000, Registers.A, 0x5678, 0x8000, "N")]
    [DataRow(0x9b, "txy", Mode.Emulation, Registers.X, 0x80, Registers.Y, 0x34, 0x80, "N")]
    [DataRow(0x9b, "txy", Mode.A16X8, Registers.X, 0x00, Registers.Y, 0x34, 0x00, "Z")]
    [DataRow(0x9b, "txy", Mode.A8X16, Registers.X, 0x1280, Registers.Y, 0x5678, 0x1280, "")]
    [DataRow(0xbb, "tyx", Mode.Emulation, Registers.Y, 0x80, Registers.X, 0x34, 0x80, "N")]
    [DataRow(0xbb, "tyx", Mode.A16X8, Registers.Y, 0x00, Registers.X, 0x34, 0x00, "Z")]
    [DataRow(0xbb, "tyx", Mode.A8X16, Registers.Y, 0x1280, Registers.X, 0x5678, 0x1280, "")]
    // the stack is in page 1 in emulation mode. With 8 bit X in native mode it's in page 0.
    [DataRow(0xba, "tsx", Mode.Emulation, Registers.Sp, 0x01f0, Registers.X, 0x34, 0xf0, "N")]
    [DataRow(0xba, "tsx", Mode.A16X8, Registers.Sp, 0x4000, Registers.X, 0x34, 0x00, "Z")]
    [DataRow(0xba, "tsx", Mode.A8X16, Registers.Sp, 0x4080, Registers.X, 0x5678, 0x4080, "")]
    [DataRow(0x9a, "txs", Mode.Emulation, Registers.X, 0x80, Registers.Sp, 0x01f0, 0x0180, "")]
    [DataRow(0x9a, "txs", Mode.A16X8, Registers.X, 0x80, Registers.Sp, 0x01f0, 0x0080, "")]
    [DataRow(0x9a, "txs", Mode.A8X16, Registers.X, 0x8000, Registers.Sp, 0x01f0, 0x8000, "")]
    [DataRow(0x1b, "tcs", Mode.Emulation, Registers.A, 0x1280, Registers.Sp, 0x01f0, 0x0180, "")]
    [DataRow(0x1b, "tcs", Mode.A8X8, Registers.A, 0x1280, Registers.Sp, 0x01f0, 0x1280, "")]
    [DataRow(0x1b, "tcs", Mode.A16X16, Registers.A, 0x8000, Registers.Sp, 0x01f0, 0x8000, "")]
    // the flags are for all 16 bits here, even in emulation mode
    [DataRow(0x3b, "tsc", Mode.Emulation, Registers.Sp, 0x0180, Registers.A, 0x5678, 0x0180, "")]
    [DataRow(0x3b, "tsc", Mode.A8X8, Registers.Sp, 0x8000, Registers.A, 0x5678, 0x8000, "N")]
    [DataRow(0x3b, "tsc", Mode.A16X16, Registers.Sp, 0x4080, Registers.A, 0x5678, 0x4080, "")]
    [DataRow(0x5b, "tcd", Mode.Emulation, Registers.A, 0x1280, Registers.D, 0x5678, 0x1280, "")]
    [DataRow(0x5b, "tcd", Mode.A8X8, Registers.A, 0x8000, Registers.D, 0x5678, 0x8000, "N")]
    [DataRow(0x5b, "tcd", Mode.A16X16, Registers.A, 0x0000, Registers.D, 0x5678, 0x0000, "Z")]
    [DataRow(0x7b, "tdc", Mode.Emulation, Registers.D, 0x1280, Registers.A, 0x5678, 0x1280, "")]
    [DataRow(0x7b, "tdc", Mode.A8X8, Registers.D, 0x8000, Registers.A, 0x5678, 0x8000, "N")]
    [DataRow(0x7b, "tdc", Mode.A16X16, Registers.D, 0x0000, Registers.A, 0x5678, 0x0000, "Z")]
    public async Task Transfer(int opcode, string code, Mode mode, Registers from, int value, Registers to, int before, int result, string flags)
    {
        using var run = await Code816.Run(mode, code, cpu =>
        {
            cpu.Register(from).Set((uint)value);
            cpu.Register(to).Set((uint)before);
        }, opcode: opcode);

        run.Compare()
            .Is(to, result)
            .Flags(flags)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    // swaps A's halves, whatever size it is. The flags are always for the 8 bits that are now the low half.
    [TestMethod]
    [DataRow(0xeb, Mode.Emulation, 0x8012, 0x1280, "N")]
    [DataRow(0xeb, Mode.A8X8, 0x8012, 0x1280, "N")]
    [DataRow(0xeb, Mode.A16X16, 0x1280, 0x8012, "")]
    [DataRow(0xeb, Mode.A16X16, 0x0012, 0x1200, "Z")]
    public async Task Xba(int opcode, Mode mode, int a, int result, string flags)
    {
        using var run = await Code816.Run(mode, "xba", cpu => cpu.A = (uint)a, opcode: opcode);

        run.Compare()
            .Is(Registers.A, result)
            .Flags(flags)
            .StoppedAt(0x812, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }
}
