using BitMagic.X16Emulator.Snapshot;

namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class IndexRegisters
{
    [TestMethod]
    [DataRow(0xe8, "inx", Mode.Emulation, Registers.X, 0xff, 0x00, "Z")]
    [DataRow(0xe8, "inx", Mode.A16X8, Registers.X, 0x7f, 0x80, "N")]
    [DataRow(0xe8, "inx", Mode.A8X16, Registers.X, 0x00ff, 0x0100, "")]
    [DataRow(0xe8, "inx", Mode.A16X16, Registers.X, 0x7fff, 0x8000, "N")]
    [DataRow(0xe8, "inx", Mode.A16X16, Registers.X, 0xffff, 0x0000, "Z")]
    [DataRow(0xc8, "iny", Mode.Emulation, Registers.Y, 0xff, 0x00, "Z")]
    [DataRow(0xc8, "iny", Mode.A16X8, Registers.Y, 0x7f, 0x80, "N")]
    [DataRow(0xc8, "iny", Mode.A8X16, Registers.Y, 0x00ff, 0x0100, "")]
    [DataRow(0xc8, "iny", Mode.A16X16, Registers.Y, 0x7fff, 0x8000, "N")]
    [DataRow(0xc8, "iny", Mode.A16X16, Registers.Y, 0xffff, 0x0000, "Z")]
    [DataRow(0xca, "dex", Mode.Emulation, Registers.X, 0x00, 0xff, "N")]
    [DataRow(0xca, "dex", Mode.A16X8, Registers.X, 0x01, 0x00, "Z")]
    [DataRow(0xca, "dex", Mode.A8X16, Registers.X, 0x0100, 0x00ff, "")]
    [DataRow(0xca, "dex", Mode.A16X16, Registers.X, 0x0000, 0xffff, "N")]
    [DataRow(0xca, "dex", Mode.A16X16, Registers.X, 0x0001, 0x0000, "Z")]
    [DataRow(0x88, "dey", Mode.Emulation, Registers.Y, 0x00, 0xff, "N")]
    [DataRow(0x88, "dey", Mode.A16X8, Registers.Y, 0x01, 0x00, "Z")]
    [DataRow(0x88, "dey", Mode.A8X16, Registers.Y, 0x0100, 0x00ff, "")]
    [DataRow(0x88, "dey", Mode.A16X16, Registers.Y, 0x0000, 0xffff, "N")]
    [DataRow(0x88, "dey", Mode.A16X16, Registers.Y, 0x0001, 0x0000, "Z")]
    public async Task Step(int opcode, string code, Mode mode, Registers register, int before, int result, string flags)
    {
        using var run = await Code816.Run(mode, code, cpu => cpu.Register(register).Set((uint)before), opcode: opcode);

        run.Compare()
            .Is(register, result)
            .Flags(flags)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }
}
