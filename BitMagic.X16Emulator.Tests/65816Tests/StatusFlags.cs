using BitMagic.X16Emulator.Snapshot;

namespace BitMagic.X16Emulator.Tests.Opcodes65816;

[TestClass]
public class StatusFlags
{
    [TestMethod]
    [DataRow(0x18, "clc", "NVDIZC", "NVDIZ")]
    [DataRow(0x38, "sec", "", "C")]
    [DataRow(0x58, "cli", "NVDIZC", "NVDZC")]
    [DataRow(0x78, "sei", "", "I")]
    [DataRow(0xb8, "clv", "NVDIZC", "NDIZC")]
    [DataRow(0xd8, "cld", "NVDIZC", "NVIZC")]
    [DataRow(0xf8, "sed", "", "D")]
    public async Task ClearAndSet(int opcode, string code, string before, string after)
    {
        foreach (var mode in Enum.GetValues<Mode>())
        {
            using var run = await Code816.Run(mode, code, cpu => cpu.SetFlags(before), opcode: opcode);

            run.Compare()
                .Flags(after)
                .StoppedAt(0x812, cycles: 2)
                .AssertNoOtherChangesExceptIo();
        }
    }

    [TestMethod]
    [DataRow(0xc2, "rep #$cf", "NVDIZC", "")]
    [DataRow(0xc2, "rep #$41", "NVDIZC", "NDIZ")]
    [DataRow(0xc2, "rep #$00", "NVDIZC", "NVDIZC")]
    [DataRow(0xe2, "sep #$cf", "", "NVDIZC")]
    [DataRow(0xe2, "sep #$41", "", "VC")]
    [DataRow(0xe2, "sep #$00", "", "")]
    public async Task Several(int opcode, string code, string before, string after)
    {
        foreach (var mode in Enum.GetValues<Mode>())
        {
            using var run = await Code816.Run(mode, code, cpu => cpu.SetFlags(before), opcode: opcode);

            run.Compare()
                .Flags(after)
                .StoppedAt(0x813, cycles: 3)
                .AssertNoOtherChangesExceptIo();
        }
    }

    // making X and Y 8 bit loses their high halves, but A keeps its
    [TestMethod]
    [DataRow(0xc2, "rep #$20", Mode.A8X8, Mode.A16X8, 0x56, 0x78)]
    [DataRow(0xc2, "rep #$10", Mode.A8X8, Mode.A8X16, 0x56, 0x78)]
    [DataRow(0xc2, "rep #$30", Mode.A8X8, Mode.A16X16, 0x56, 0x78)]
    [DataRow(0xe2, "sep #$20", Mode.A16X16, Mode.A8X16, 0x3456, 0x5678)]
    [DataRow(0xe2, "sep #$10", Mode.A16X16, Mode.A16X8, 0x56, 0x78)]
    [DataRow(0xe2, "sep #$30", Mode.A16X16, Mode.A8X8, 0x56, 0x78)]
    // emulation mode's always 8 bit
    [DataRow(0xc2, "rep #$30", Mode.Emulation, Mode.Emulation, 0x56, 0x78)]
    public async Task Sizes(int opcode, string code, Mode before, Mode after, int x, int y)
    {
        using var run = await Code816.Run(before, code, cpu =>
        {
            cpu.A = 0x1234;
            (cpu.X, cpu.Y) = before.X16() ? (0x3456u, 0x5678u) : (0x56, 0x78);
        }, opcode: opcode);

        run.Compare()
            .Is(Registers.A, 0x1234)
            .Is(Registers.X, x)
            .Is(Registers.Y, y)
            .Is(CpuFlags.Memory8Bit, !after.A16())
            .Is(CpuFlags.Index8Bit, !after.X16())
            .Flags("")
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    // the code after it is for the new sizes, which is the whole point
    [TestMethod]
    public async Task Sizes_AreUsedStraightAway()
    {
        using var run = await Code816.Run(Mode.A8X8, @"
                rep #$30
                lda #$1234
                ldx #$5678
                sep #$20
                lda #$ff
                sep #$10
                ldy #$9a");

        run.Compare()
            .Is(Registers.A, 0x12ff)
            .Is(Registers.X, 0x78)
            .Is(Registers.Y, 0x9a)
            .Flags("N")
            .StoppedAt(0x821, cycles: 3 + 3 + 3 + 3 + 2 + 3 + 2)
            .AssertNoOtherChangesExceptIo();
    }

    // swaps the carry with the emulation flag
    [TestMethod]
    [DataRow(0xfb)]
    public async Task Xce_ToNative(int opcode)
    {
        using var run = await Code816.Run(Mode.Emulation, "xce", cpu => cpu.SetFlags("N"), opcode: opcode);

        run.Compare()
            .Is(Registers.E, 0)
            .Flags("NCMX") // still 8 bit
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    [DataRow(0xfb)]
    public async Task Xce_ToEmulation(int opcode)
    {
        using var run = await Code816.Run(Mode.A16X16, "xce", cpu =>
        {
            (cpu.A, cpu.X, cpu.Y, cpu.StackPointer, cpu.D, cpu.Dbr) = (0x1234, 0x3456, 0x5678, 0x4010, 0x2000, 0x12);
            cpu.SetFlags("ZC");
        }, opcode: opcode);

        run.Compare()
            .Is(Registers.E, 1)
            .Is(Registers.X, 0x56)
            .Is(Registers.Y, 0x78)
            .Is(Registers.Sp, 0x0110)
            .Flags("ZMX")
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo(); // A, D and the data bank are as they were
    }

    [TestMethod]
    [DataRow(Mode.Emulation, "C", 1)]
    [DataRow(Mode.A16X16, "", 0)]
    public async Task Xce_NoChange(Mode mode, string flags, int emulation)
    {
        using var run = await Code816.Run(mode, "xce", cpu => cpu.SetFlags(flags));

        run.Compare()
            .Is(Registers.E, emulation)
            .Flags(flags)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }
}
