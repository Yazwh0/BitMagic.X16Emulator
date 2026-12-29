using BitMagic.X16Emulator.Snapshot;

namespace BitMagic.X16Emulator.Tests.Opcodes65816;

// What the core keeps for the debugger: the history, which instruction pushed what, and breakpoints.
[TestClass]
public class Debugging
{
    [TestMethod]
    public async Task History_Native()
    {
        using var run = await Code816.Run(Mode.A16X8, "lda $123456", cpu =>
        {
            (cpu.A, cpu.X, cpu.Y, cpu.StackPointer, cpu.D, cpu.Dbr, cpu.Pbr) = (0x1234, 0x56, 0x78, 0x5000, 0x2034, 0x21, 0x43);
            cpu.SetFlags("NC");
        }, e =>
        {
            e.Memory[0] = 5;
            e.Memory[1] = 7;
            e.Write(0x3456, 0x34, 0x12);
        });

        // the stp is the last entry, before it's the lda
        var entry = run.Emulator.History[(int)run.Emulator.HistoryPosition - 2];

        Assert.AreEqual((0xaf, 0x3456, 0x12), (entry.OpCode, entry.Params, entry.ParamsHigh));
        Assert.AreEqual(0x810, entry.PC);
        Assert.AreEqual((0x34, 0x12), (entry.A, entry.AHigh));
        Assert.AreEqual((0x56, 0x00), (entry.X, entry.XHigh));
        Assert.AreEqual((0x78, 0x00), (entry.Y, entry.YHigh));
        Assert.AreEqual((0x00, 0x50), (entry.SP, entry.SPHigh));
        Assert.AreEqual((0x2034, 0x21, 0x43, 0), (entry.D, entry.Dbr, entry.Pbr, entry.Emulation));
        Assert.AreEqual((5, 7), (entry.RamBank, entry.RomBank));
        Assert.AreEqual("[N  X   C]", run.Emulator.Cpu.FlagsText(entry.Flags));
    }

    [TestMethod]
    public async Task History_Emulation()
    {
        using var run = await Code816.Run(Mode.Emulation, "nop", cpu => (cpu.A, cpu.X) = (0x1234, 0x56));
        var entry = run.Emulator.History[(int)run.Emulator.HistoryPosition - 2];

        Assert.AreEqual((0xea, 0x810), (entry.OpCode, entry.PC));
        Assert.AreEqual((0x34, 0x12, 0x56), (entry.A, entry.AHigh, entry.X));
        Assert.AreEqual((0xf0, 0x01, 1), (entry.SP, entry.SPHigh, entry.Emulation));
    }

    // it's an instruction each time round to the CPU, but that isn't worth 4000 entries
    [TestMethod]
    public async Task History_BlockMoveIsOneEntry()
    {
        using var run = await Code816.Run(Mode.A16X16, "nop\nmvn $00,$00", cpu => (cpu.A, cpu.X, cpu.Y) = (0x0fff, 0x3000, 0x4000));
        var position = (int)run.Emulator.HistoryPosition;

        Assert.AreEqual((0xea, 0x54, 0xdb), (run.Emulator.History[position - 3].OpCode, run.Emulator.History[position - 2].OpCode, run.Emulator.History[position - 1].OpCode));
    }

    // each byte on the stack has the instruction that pushed it, wherever the stack is
    [TestMethod]
    [DataRow("pha", 2)]
    [DataRow("jsr $4000", 2)]
    [DataRow("jsl $4000", 3)]
    [DataRow("cop #$00", 4)]
    public async Task StackInfo(string code, int bytes)
    {
        using var run = await Code816.Run(Mode.A16X16, code, cpu => cpu.StackPointer = 0x5000, e =>
        {
            e.Memory[0] = 5;
            e.Memory[1] = 0;
            e.SetVector(0xffe4, 0x4000);
            e.Memory[0x4000] = 0xdb;
        });

        // the ROM bank, RAM bank and address
        for (var i = 0; i < bytes; i++)
            Assert.AreEqual($"{0x00050810:X8}", $"{run.Emulator.StackInfo[0x5000 - i]:X8}", $"${0x5000 - i:X4}");

        Assert.AreEqual(0u, run.Emulator.StackInfo[0x5000 - bytes]);
    }

    // the debugger puts one on a return address to stop when it's been used, for a step out. It's on its last byte.
    [TestMethod]
    [DataRow("rts", Mode.Emulation, 0x01f0, 2)]
    [DataRow("rts", Mode.A16X16, 0x5000, 2)]
    [DataRow("rtl", Mode.A16X16, 0x5000, 3)]
    public async Task StackBreakpoint(string code, Mode mode, int sp, int bytes)
    {
        using var run = await Code816.Run(mode, $"stp\n{code}", cpu => cpu.StackPointer = (uint)sp, e =>
        {
            e.Write(sp + 1, 0xff, 0x3f, 0x00);
            e.StackBreakpoints[sp + bytes] = 1;
        });

        run.Emulator.EmulateWithTimeout();

        run.Compare()
            .ResultIs(Emulator.BreakpointSourceType.Stack)
            .Is(Registers.Pc, 0x4000)
            .Is(Registers.Sp, sp + bytes)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual(0, run.Emulator.StackBreakpoints[sp + bytes], "It's only for once.");
    }

    // stops before it, and carrying on does all of it rather than stopping for each byte
    [TestMethod]
    public async Task Breakpoint_OnABlockMove()
    {
        using var run = await Code816.Run(Mode.A16X16, "nop\nmvn $00,$00", cpu => (cpu.A, cpu.X, cpu.Y) = (0x0fff, 0x3000, 0x4000), e => e.Breakpoints[0x811] = 1, expect: Emulator.EmulatorResult.Breakpoint);

        Assert.AreEqual((0x811u, 0x0fffu), (run.Emulator.Cpu.Pc, run.Emulator.Cpu.A));

        Assert.AreEqual(Emulator.EmulatorResult.DebugOpCode, run.Emulator.EmulateWithTimeout());
        Assert.AreEqual((0x815u, 0xffffu), (run.Emulator.Cpu.Pc, run.Emulator.Cpu.A));
    }

    [TestMethod]
    public async Task Step_OverABlockMove()
    {
        using var run = await Code816.Run(Mode.A16X16, "stp\nmvn $00,$00\nnop", cpu => (cpu.A, cpu.X, cpu.Y) = (0x0fff, 0x3000, 0x4000));

        run.Emulator.Stepping = true;
        Assert.AreEqual(Emulator.EmulatorResult.Stepping, run.Emulator.EmulateWithTimeout());
        Assert.AreEqual((0x814u, 0xffffu), (run.Emulator.Cpu.Pc, run.Emulator.Cpu.A));
    }

    [TestMethod]
    public async Task SavedState()
    {
        using var run = await Code816.Run(Mode.A16X8, "stp\nadc #$1111", cpu =>
            (cpu.A, cpu.X, cpu.Y, cpu.StackPointer, cpu.D, cpu.Dbr, cpu.Pbr) = (0x1234, 0x56, 0x78, 0x5000, 0x2034, 0x21, 0x43));

        using var file = new MemoryStream();
        SavedStateFile.Write(file, run.Emulator.SaveState(), new SnapshotFileInfo());
        file.Position = 0;
        var state = SavedStateFile.Read(file).State;

        Assert.AreEqual("WDC65c816", state.CpuName);

        using var other = new Emulator(new EmulatorOptions { Cpu = "WDC65c816", ZiModemHostOverride = new MockZiModemHost().Exports });
        other.RestoreState(state);

        Assert.AreEqual(Emulator.EmulatorResult.DebugOpCode, other.EmulateWithTimeout());

        var cpu = (Cpu65816)other.Cpu;
        Assert.AreEqual((0x2345u, 0x56u, 0x78u, 0x5000u, 0x2034u, 0x21u, 0x43u), (cpu.A, cpu.X, cpu.Y, cpu.StackPointer, cpu.D, cpu.Dbr, cpu.Pbr));
        Assert.AreEqual((false, false, true), (cpu.Emulation, cpu.Memory8Bit, cpu.Index8Bit));

        using var another = new Emulator(new EmulatorOptions { ZiModemHostOverride = new MockZiModemHost().Exports });
        Assert.IsFalse(another.CanRestore(state, out var error));
        StringAssert.Contains(error, "different CPU");
    }
}
