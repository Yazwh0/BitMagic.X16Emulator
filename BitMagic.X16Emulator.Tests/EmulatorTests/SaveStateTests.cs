using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class SaveStateTests
{
    // counts vsync irqs in $02 while writing ram, banked ram and vram, stops at the breakpoint on $810 each time round
    private const string Program = /*lang=bmasm*/ @"
                .machine CommanderX16R40
                .org $810
                nop
                lda #01
                sta IEN
                lda #$10
                sta ADDRx_H
                cli
        .loop:
                inc $1000
                lda $1000
                sta DATA0
                ldx #3
                stx RAM_BANK
                sta $a000
                ldy #0
        .delay:
                dey
                bne delay
                lda $02
                cmp #50
                bne loop
                stp
                .org $900
                inc $02
                lda #01
                sta ISR
                rti";

    private const int Loop = 0x81c; // .loop, after the 12 bytes of setup

    [TestMethod]
    public async Task RestoreState_PutsMachineBack()
    {
        using var emulator = Create();
        emulator.Breakpoints[Loop] = 1;

        await X16Test.Code(Program).Expect(Emulator.EmulatorResult.Breakpoint).Run(emulator);
        RunHits(emulator, 20);

        var saved = emulator.SaveState();
        var (clock, pc, a, x, y, sp) = (emulator.Clock, emulator.Pc, emulator.A, emulator.X, emulator.Y, emulator.StackPointer);
        var memory = emulator.Memory.ToArray();
        var ramBank = emulator.RamBank.ToArray();
        var vram = emulator.Vera.Vram.ToArray();
        var frame = emulator.Vera.Frame_Count;

        RunHits(emulator, 200);
        Assert.AreNotEqual(clock, emulator.Clock);
        Assert.AreNotEqual(memory[0x1000], emulator.Memory[0x1000]);

        emulator.RestoreState(saved);

        Assert.AreEqual(clock, emulator.Clock);
        Assert.AreEqual(pc, emulator.Pc);
        Assert.AreEqual(a, emulator.A);
        Assert.AreEqual(x, emulator.X);
        Assert.AreEqual(y, emulator.Y);
        Assert.AreEqual(sp, emulator.StackPointer);
        Assert.AreEqual(frame, emulator.Vera.Frame_Count);
        CollectionAssert.AreEqual(memory, emulator.Memory.ToArray());
        CollectionAssert.AreEqual(ramBank, emulator.RamBank.ToArray());
        CollectionAssert.AreEqual(vram, emulator.Vera.Vram.ToArray());
    }

    [TestMethod]
    public async Task RestoreState_RunsTheSame()
    {
        using var emulator = Create();
        emulator.Breakpoints[Loop] = 1;

        await X16Test.Code(Program).Expect(Emulator.EmulatorResult.Breakpoint).Run(emulator);
        RunHits(emulator, 10);

        var saved = emulator.SaveState();

        Assert.AreEqual(Emulator.EmulatorResult.DebugOpCode, RunToEnd(emulator));
        var first = Capture(emulator);

        emulator.RestoreState(saved);

        Assert.AreEqual(Emulator.EmulatorResult.DebugOpCode, RunToEnd(emulator));
        var second = Capture(emulator);

        Assert.AreEqual(50, emulator.Memory[0x02]);
        Assert.AreEqual(first.Clock, second.Clock);
        Assert.AreEqual(first.Pc, second.Pc);
        Assert.AreEqual(first.Frame, second.Frame);
        Assert.AreEqual(first.Beam, second.Beam);
        CollectionAssert.AreEqual(first.Memory, second.Memory);
        CollectionAssert.AreEqual(first.Vram, second.Vram);
    }

    [TestMethod]
    public async Task RestoreState_KeepsBreakpoints()
    {
        using var emulator = Create();
        emulator.Breakpoints[Loop] = 1;

        await X16Test.Code(Program).Expect(Emulator.EmulatorResult.Breakpoint).Run(emulator);

        var saved = emulator.SaveState();

        // breakpoints changed after the save are what's used after the restore
        emulator.Breakpoints[Loop] = 0;
        emulator.SetBeamBreakpoints([Emulator.BeamOffset(0, 240)]);

        RunHits(emulator, 5);
        emulator.RestoreState(saved);

        Assert.AreEqual(0u, emulator.Breakpoints[Loop] & 1); // the core keeps its own flags in the other bits
        Assert.AreEqual(Emulator.BeamOffset(0, 240), emulator.GetBeamBreakpointOffset(0));
        Assert.IsTrue(emulator.Vera.Beam_Breakpoint_Next > emulator.Clock, "Beam breakpoint should be ahead of the restored clock.");

        Assert.AreEqual(Emulator.EmulatorResult.Breakpoint, emulator.EmulateWithTimeout());
        Assert.IsTrue((emulator.BreakpointSource & Emulator.BreakpointSourceType.Beam) != 0);
        Assert.AreEqual(240, emulator.Vera.Beam_Y);
    }

    [TestMethod]
    public void RestoreState_RejectsOtherHistorySize()
    {
        using var emulator = new Emulator();
        var saved = emulator.SaveState();

        emulator.SetOptions(new EmulatorOptions { HistorySize = emulator.Options.HistorySize * 2 });

        Assert.ThrowsExactly<ArgumentException>(() => emulator.RestoreState(saved));
    }

    [TestMethod]
    public async Task SavedStateFile_RunsTheSameInAnotherEmulator()
    {
        using var emulator = Create();
        emulator.Breakpoints[Loop] = 1;

        await X16Test.Code(Program).Expect(Emulator.EmulatorResult.Breakpoint).Run(emulator);
        RunHits(emulator, 10);

        using var file = new MemoryStream();
        SavedStateFile.Write(file, emulator.SaveState(), new SnapshotFileInfo { Name = "test", RomSha256 = emulator.RomHash() },
            [("extra.txt", "hello"u8.ToArray())]);

        Assert.AreEqual(Emulator.EmulatorResult.DebugOpCode, RunToEnd(emulator));
        var first = Capture(emulator);

        // a fresh emulator with the same rom, as if the file had been loaded in another session
        using var other = Create();
        other.Breakpoints[Loop] = 1;
        file.Position = 0;
        var contents = SavedStateFile.Read(file);

        Assert.AreEqual("test", contents.Info.Name);
        Assert.AreEqual(emulator.RomHash(), contents.Info.RomSha256);
        Assert.AreEqual("hello", System.Text.Encoding.UTF8.GetString(contents.Files["extra.txt"]));
        Assert.IsTrue(other.CanRestore(contents.State, out var error), error);

        other.RestoreState(contents.State);

        Assert.AreEqual(Emulator.EmulatorResult.DebugOpCode, RunToEnd(other));
        var second = Capture(other);

        Assert.AreEqual(50, other.Memory[0x02]);
        Assert.AreEqual(first.Clock, second.Clock);
        Assert.AreEqual(first.Pc, second.Pc);
        Assert.AreEqual(first.Frame, second.Frame);
        CollectionAssert.AreEqual(first.Memory, second.Memory);
        CollectionAssert.AreEqual(first.Vram, second.Vram);
    }

    // version 1 snapshots were taken before CpuState gained FrameDone and Vera_Reset_End at the end, version 2 before
    // Vera_Reset_End, so their state is that much shorter. Up to version 3 the registers were in CpuState, and there were no
    // CPU routines in it: this puts them back to where they were
    [TestMethod]
    [DataRow(1, 2 * sizeof(ulong))]
    [DataRow(2, sizeof(ulong))]
    [DataRow(3, 0)]
    public void SavedStateFile_ReadsOlderVersions(int version, int shorter)
    {
        using var emulator = new Emulator();
        emulator.Memory[0x02] = 0x42;
        (emulator.Pc, emulator.StackPointer, emulator.A, emulator.X, emulator.Y) = (0x1234, 0x1f0, 0x56, 0x78, 0x9a);
        (emulator.Carry, emulator.Overflow, emulator.InterruptDisable) = (true, true, true);
        emulator.Nmi = true;                            // just after the registers
        emulator.Vera.Data0_Address = 0x1abcd;          // between the routines and the registers

        const int routines = 280, routinesSize = 48, registers = 1120, registersSize = 14, cpuTypeSize = 6;

        using var file = new MemoryStream();
        SavedStateFile.Write(file, emulator.SaveState(), new SnapshotFileInfo());

        using var old = new MemoryStream();
        file.Position = 0;
        using (var source = new System.IO.Compression.ZipArchive(file, System.IO.Compression.ZipArchiveMode.Read, true))
        using (var target = new System.IO.Compression.ZipArchive(old, System.IO.Compression.ZipArchiveMode.Create, true))
        {
            foreach (var entry in source.Entries)
            {
                var data = new MemoryStream();
                using (var s = entry.Open())
                    s.CopyTo(data);
                var bytes = data.ToArray();

                if (entry.FullName == "memory/cpu_65c02.bin")
                    continue;

                if (entry.FullName == "cpu_state.bin")
                {
                    bytes =
                    [
                        .. bytes[..routines],
                        .. bytes[(routines + routinesSize)..(registers + routinesSize)],
                        .. emulator.Cpu.StateData,
                        .. bytes[(registers + routinesSize + cpuTypeSize)..]
                    ];
                    Assert.AreEqual(1581, bytes.Length);
                    Assert.AreEqual(registersSize, emulator.Cpu.StateData.Length);
                    bytes = bytes[..^shorter];
                }
                else if (entry.FullName == "snapshot.json")
                {
                    var json = System.Text.Json.Nodes.JsonNode.Parse(bytes)!;
                    json["version"] = version;
                    json["cpuStateSize"] = 1581 - shorter;
                    json["buffers"]!.AsArray().RemoveAt(0);
                    bytes = System.Text.Encoding.UTF8.GetBytes(json.ToJsonString());
                }

                using var t = target.CreateEntry(entry.FullName).Open();
                t.Write(bytes);
            }
        }

        old.Position = 0;
        var contents = SavedStateFile.Read(old);

        using var other = new Emulator();
        Assert.IsTrue(other.CanRestore(contents.State, out var error), error);
        other.RestoreState(contents.State);

        Assert.AreEqual(0x42, other.Memory[0x02]);
        Assert.AreNotEqual(0ul, other.State.FrameDone, "The restored state should have this emulator's frame hook.");
        Assert.IsFalse(other.Vera.Resetting);

        Assert.AreEqual((0x1234, 0x1f0), (other.Pc, other.StackPointer));
        Assert.AreEqual((0x56, 0x78, 0x9a), (other.A, other.X, other.Y));
        Assert.AreEqual("[ V   I C]", other.Cpu.FlagsText());
        Assert.IsTrue(other.Nmi);
        Assert.AreEqual(0x1abcd, other.Vera.Data0_Address);
        Assert.AreEqual(0x1234, contents.State.Pc);
    }

    [TestMethod]
    public void RestoreState_RejectsAnotherCpu()
    {
        using var emulator = new Emulator();

        using var file = new MemoryStream();
        SavedStateFile.Write(file, emulator.SaveState(), new SnapshotFileInfo());

        using (var zip = new System.IO.Compression.ZipArchive(file, System.IO.Compression.ZipArchiveMode.Update, true))
        {
            using var info = zip.GetEntry("snapshot.json")!.Open();
            var json = System.Text.Json.Nodes.JsonNode.Parse(info)!;
            json["buffers"]![0]!["name"] = "cpu_z80";
            info.SetLength(0);
            info.Write(System.Text.Encoding.UTF8.GetBytes(json.ToJsonString()));
        }

        file.Position = 0;
        Assert.IsFalse(emulator.CanRestore(SavedStateFile.Read(file).State, out var error));
        StringAssert.Contains(error, "different CPU");
    }

    [TestMethod]
    public void SavedStateFile_HasTheVeraParts()
    {
        using var emulator = new Emulator();
        emulator.Vera.Vram[0x1fa00] = 0x12;
        emulator.Memory[0x9f29] = 0x21;

        using var file = new MemoryStream();
        SavedStateFile.Write(file, emulator.SaveState(), new SnapshotFileInfo());
        file.Position = 0;

        using var zip = new System.IO.Compression.ZipArchive(file);
        var vram = new MemoryStream();
        zip.GetEntry("memory/vram.bin")!.Open().CopyTo(vram);

        Assert.AreEqual(Emulator.VramSize, (int)vram.Length);
        Assert.AreEqual(0x12, vram.ToArray()[0x1fa00]);

        file.Position = 0;
        var info = SavedStateFile.Read(file).Info;
        Assert.AreEqual(SavedStateFile.Format, info.Format);
        Assert.AreEqual(64, info.Vera.Io.Length); // $9f20-$9f3f as hex
        Assert.AreEqual("21", info.Vera.Io.Substring(9 * 2, 2));
        Assert.AreEqual(640, info.Vera.DcHStop);
    }

    [TestMethod]
    public async Task SavedStateFile_LeavesOutTheHistory()
    {
        using var emulator = Create();
        emulator.Breakpoints[Loop] = 1;

        await X16Test.Code(Program).Expect(Emulator.EmulatorResult.Breakpoint).Run(emulator);
        RunHits(emulator, 10);
        Assert.AreNotEqual(0ul, emulator.HistoryPosition);

        using var file = new MemoryStream();
        SavedStateFile.Write(file, emulator.SaveState(), new SnapshotFileInfo());

        file.Position = 0;
        using (var zip = new System.IO.Compression.ZipArchive(file, System.IO.Compression.ZipArchiveMode.Read, true))
            Assert.IsNull(zip.GetEntry("memory/history.bin"));

        // without a history, it'll go into an emulator with a different history size
        using var other = Create();
        other.SetOptions(new EmulatorOptions { HistorySize = other.Options.HistorySize * 2 });
        other.Breakpoints[Loop] = 1;
        other.History[5].PC = 0x1234;

        file.Position = 0;
        var contents = SavedStateFile.Read(file);
        Assert.IsTrue(contents.State.HistoryOmitted);
        Assert.IsTrue(other.CanRestore(contents.State, out var error), error);

        other.RestoreState(contents.State);

        Assert.AreEqual(0ul, other.HistoryPosition);
        Assert.AreEqual(0, other.History[5].PC);
        Assert.AreEqual(Emulator.EmulatorResult.DebugOpCode, RunToEnd(other));
        Assert.AreEqual(50, other.Memory[0x02]);
    }

    [TestMethod]
    public async Task SavedStateFile_KeepsTheHistoryIfAsked()
    {
        using var emulator = Create();
        emulator.Breakpoints[Loop] = 1;

        await X16Test.Code(Program).Expect(Emulator.EmulatorResult.Breakpoint).Run(emulator);
        RunHits(emulator, 10);
        var position = emulator.HistoryPosition;
        var history = emulator.History.ToArray();

        using var file = new MemoryStream();
        SavedStateFile.Write(file, emulator.SaveState(), new SnapshotFileInfo(), includeHistory: true);

        using var other = Create();
        file.Position = 0;
        var contents = SavedStateFile.Read(file);
        Assert.IsFalse(contents.State.HistoryOmitted);

        other.RestoreState(contents.State);

        Assert.AreEqual(position, other.HistoryPosition);
        CollectionAssert.AreEqual(history, other.History.ToArray());
    }

    [TestMethod]
    public void SavedStateFile_RejectsOtherFiles()
    {
        using var file = new MemoryStream();
        using (var zip = new System.IO.Compression.ZipArchive(file, System.IO.Compression.ZipArchiveMode.Create, true))
        {
            using var s = zip.CreateEntry("snapshot.json").Open();
            s.Write("{\"format\":\"something-else\"}"u8);
        }

        file.Position = 0;
        Assert.ThrowsExactly<InvalidDataException>(() => SavedStateFile.Read(file));
    }

    private static void RunHits(Emulator emulator, int count)
    {
        for (var i = 0; i < count; i++)
            Assert.AreEqual(Emulator.EmulatorResult.Breakpoint, emulator.EmulateWithTimeout(), $"Hit {i}");
    }

    private static Emulator.EmulatorResult RunToEnd(Emulator emulator)
    {
        Emulator.EmulatorResult result;
        while ((result = emulator.EmulateWithTimeout()) == Emulator.EmulatorResult.Breakpoint)
        {
        }

        return result;
    }

    private static (ulong Clock, ushort Pc, uint Frame, uint Beam, byte[] Memory, byte[] Vram) Capture(Emulator emulator) =>
        (emulator.Clock, emulator.Pc, emulator.Vera.Frame_Count, emulator.Vera.Beam_Position, emulator.Memory.ToArray(), emulator.Vera.Vram.ToArray());

    private static Emulator Create()
    {
        var emulator = new Emulator(); // caller disposes

        emulator.InterruptHit = InterruptSource.None;
        emulator.InterruptMask = InterruptSource.None;

        emulator.RomBank[0x3ffe] = 0x00;
        emulator.RomBank[0x3fff] = 0x09;

        return emulator;
    }
}
