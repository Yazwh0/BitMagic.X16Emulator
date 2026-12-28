using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static BitMagic.X16Emulator.Emulator.VeraState;

namespace BitMagic.X16Emulator.Tests.Debugging.Vram;

[TestClass]
public class STA
{
    [TestMethod]
    public async Task Write_Data0_Abs()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp         ; $810
                sta DATA0   ; $811
                sta DATA0   ; $814
                sta DATA0   ; $817 - break before the read happens
                sta DATA0
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.VramBreakpoints[0x0003] = (byte)VeraBreakpointType.Write;
                e.Vera.Vram.Set(new byte[] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06 });
                e.Vera.Data0_Address = 0x00001;
                e.Vera.Data0_Step = 0x01;
                e.A = 0xaa;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.Pc, 0x817)
            .Is(MemoryAreas.Ram, 0x9f20, 0x03)
            .Is(MemoryAreas.Ram, 0x9f23, 0x03)
            .Is(MemoryAreas.Vram, 0x00, new byte[] { 0x00, 0xaa, 0xaa, 0x03, 0x04, 0x05, 0x06 })
            .ResultIs(Emulator.BreakpointSourceType.Vram)
            .AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task Write_Data0_Abs_NoBreak()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp         ; $810
                sta DATA0   ; $811
                sta DATA0   ; $814
                sta DATA0   ; $817 - break before the read happens
                sta DATA0
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.VramBreakpoints[0x0003] = (byte)VeraBreakpointType.Read;
                e.Vera.Vram.Set(new byte[] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06 });
                e.Vera.Data0_Address = 0x00001;
                e.Vera.Data0_Step = 0x01;
                e.A = 0xaa;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.Pc, 0x821)
            .Is(MemoryAreas.Ram, 0x9f20, 0x06)
            .Is(MemoryAreas.Ram, 0x9f23, 0x06)
            .Is(MemoryAreas.Vram, 0x00, new byte[] { 0x00, 0xaa, 0xaa, 0xaa, 0xaa, 0xaa, 0x06 })
            .AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task Write_Data0_Abs_Continue()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp         ; $810
                sta DATA0   ; $811
                sta DATA0   ; $814
                sta DATA0   ; $817 - break before the read happens
                sta DATA0
                sta DATA0
                stp")
            .Setup(e =>
            {
                e.VramBreakpoints[0x0003] = (byte)VeraBreakpointType.Write;
                e.Vera.Vram.Set(new byte[] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06 });
                e.Vera.Data0_Address = 0x00001;
                e.Vera.Data0_Step = 0x01;
                e.A = 0xaa;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Snap();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.Pc, 0x821)
            .Is(MemoryAreas.Ram, 0x9f20, 0x06)
            .Is(MemoryAreas.Ram, 0x9f23, 0x06)
            .Is(MemoryAreas.Vram, 0x00, new byte[] { 0x00, 0xaa, 0xaa, 0xaa, 0xaa, 0xaa, 0x06 })
            .AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task Write_Data0_X_NoCross()
    {
        // sta $abcd, x which doesn't cross a boundary will cause a read before the write
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp            ; $810
                sta $9f00, x   ; $811
                sta $9f00, x   ; $814
                sta $9f00, x   ; $817 - break before the read happens
                sta $9f00, x
                sta $9f00, x
                stp")
            .Setup(e =>
            {
                e.VramBreakpoints[0x0006] = (byte)VeraBreakpointType.Write;
                e.Vera.Vram.Set(new byte[] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08 });
                e.Vera.Data0_Address = 0x00001;
                e.Vera.Data0_Step = 0x01;
                e.A = 0xaa;
                e.X = 0x23;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.Pc, 0x817)
            .Is(MemoryAreas.Ram, 0x9f20, 0x05)
            .Is(MemoryAreas.Ram, 0x9f23, 0x05)
            .Is(MemoryAreas.Vram, 0x00, new byte[] { 0x00, 0x01, 0xaa, 0x03, 0xaa, 0x05, 0x06, 0x07, 0x08 })
            .ResultIs(Emulator.BreakpointSourceType.Vram)
            .AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task Write_Data0_X_Cross()
    {
        // sta $abcd, x which doesn't cross a boundary will cause a read before the write
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp            ; $810
                sta $9eff, x   ; $811
                sta $9eff, x   ; $814
                sta $9eff, x   ; $817 - break before the read happens
                sta $9eff, x
                sta $9eff, x
                stp")
            .Setup(e =>
            {
                e.VramBreakpoints[0x0003] = (byte)VeraBreakpointType.Write;
                e.Vera.Vram.Set(new byte[] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08 });
                e.Vera.Data0_Address = 0x00001;
                e.Vera.Data0_Step = 0x01;
                e.A = 0xaa;
                e.X = 0x24;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.Pc, 0x817)
            .Is(MemoryAreas.Ram, 0x9f20, 0x03)
            .Is(MemoryAreas.Ram, 0x9f23, 0x03)
            .Is(MemoryAreas.Vram, 0x00, new byte[] { 0x00, 0xaa, 0xaa, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08 })
            .ResultIs(Emulator.BreakpointSourceType.Vram)
            .AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task Write_Data0_Y_NoCross()
    {
        // sta $abcd, y which doesn't cross a boundary will cause a read before the write
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp            ; $810
                sta $9f00, y   ; $811
                sta $9f00, y   ; $814
                sta $9f00, y   ; $817 - break before the read happens
                sta $9f00, y
                sta $9f00, y
                stp")
            .Setup(e =>
            {
                e.VramBreakpoints[0x0006] = (byte)VeraBreakpointType.Write;
                e.Vera.Vram.Set(new byte[] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08 });
                e.Vera.Data0_Address = 0x00001;
                e.Vera.Data0_Step = 0x01;
                e.A = 0xaa;
                e.Y = 0x23;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.Pc, 0x817)
            .Is(MemoryAreas.Ram, 0x9f20, 0x05)
            .Is(MemoryAreas.Ram, 0x9f23, 0x05)
            .Is(MemoryAreas.Vram, 0x00, new byte[] { 0x00, 0x01, 0xaa, 0x03, 0xaa, 0x05, 0x06, 0x07, 0x08 })
            .ResultIs(Emulator.BreakpointSourceType.Vram)
            .AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task Write_Data0_Y_Cross()
    {
        // sta $abcd, y which doesn't cross a boundary will cause a read before the write
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp            ; $810
                sta $9eff, y   ; $811
                sta $9eff, y   ; $814
                sta $9eff, y   ; $817 - break before the read happens
                sta $9eff, y
                sta $9eff, y
                stp")
            .Setup(e =>
            {
                e.VramBreakpoints[0x0003] = (byte)VeraBreakpointType.Write;
                e.Vera.Vram.Set(new byte[] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08 });
                e.Vera.Data0_Address = 0x00001;
                e.Vera.Data0_Step = 0x01;
                e.A = 0xaa;
                e.Y = 0x24;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.Pc, 0x817)
            .Is(MemoryAreas.Ram, 0x9f20, 0x03)
            .Is(MemoryAreas.Ram, 0x9f23, 0x03)
            .Is(MemoryAreas.Vram, 0x00, new byte[] { 0x00, 0xaa, 0xaa, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08 })
            .ResultIs(Emulator.BreakpointSourceType.Vram)
            .AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task Write_Data0_Ind()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp         ; $810
                sta ($10)   ; $811
                sta ($10)   ; $813
                sta ($10)   ; $815 - break before the read happens
                sta ($10)
                sta ($10)
                stp")
            .Setup(e =>
            {
                e.VramBreakpoints[0x0003] = (byte)VeraBreakpointType.Write;
                e.Vera.Vram.Set(new byte[] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06 });
                e.Memory.Set(new byte[] { 0x23, 0x9f }, 0x10);
                e.Vera.Data0_Address = 0x00001;
                e.Vera.Data0_Step = 0x01;
                e.A = 0xaa;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.Pc, 0x815)
            .Is(MemoryAreas.Ram, 0x9f20, 0x03)
            .Is(MemoryAreas.Ram, 0x9f23, 0x03)
            .Is(MemoryAreas.Vram, 0x00, new byte[] { 0x00, 0xaa, 0xaa, 0x03, 0x04, 0x05, 0x06 })
            .ResultIs(Emulator.BreakpointSourceType.Vram)
            .AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task Write_Data0_IndX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp           ; $810
                sta ($0a,x)   ; $811
                sta ($0a,x)   ; $813
                sta ($0a,x)   ; $815 - break before the read happens
                sta ($0a,x)
                sta ($0a,x)
                stp")
            .Setup(e =>
            {
                e.VramBreakpoints[0x0003] = (byte)VeraBreakpointType.Write;
                e.Vera.Vram.Set(new byte[] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06 });
                e.Memory.Set(new byte[] { 0x23, 0x9f }, 0x10);
                e.Vera.Data0_Address = 0x00001;
                e.Vera.Data0_Step = 0x01;
                e.A = 0xaa;
                e.X = 0x06;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.Pc, 0x815)
            .Is(MemoryAreas.Ram, 0x9f20, 0x03)
            .Is(MemoryAreas.Ram, 0x9f23, 0x03)
            .Is(MemoryAreas.Vram, 0x00, new byte[] { 0x00, 0xaa, 0xaa, 0x03, 0x04, 0x05, 0x06 })
            .ResultIs(Emulator.BreakpointSourceType.Vram)
            .AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task Write_Data0_IndY()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp            ; $810
                sta ($10), y   ; $811
                sta ($10), y   ; $813
                sta ($10), y   ; $815 - break before the read happens
                sta ($10), y
                sta ($10), y
                stp")
            .Setup(e =>
            {
                e.VramBreakpoints[0x0003] = (byte)VeraBreakpointType.Write;
                e.Vera.Vram.Set(new byte[] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06 });
                e.Memory.Set(new byte[] { 0x20, 0x9f }, 0x10);
                e.Vera.Data0_Address = 0x00001;
                e.Vera.Data0_Step = 0x01;
                e.A = 0xaa;
                e.Y = 0x03;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.Pc, 0x815)
            .Is(MemoryAreas.Ram, 0x9f20, 0x03)
            .Is(MemoryAreas.Ram, 0x9f23, 0x03)
            .Is(MemoryAreas.Vram, 0x00, new byte[] { 0x00, 0xaa, 0xaa, 0x03, 0x04, 0x05, 0x06 })
            .ResultIs(Emulator.BreakpointSourceType.Vram)
            .AssertNoOtherChanges();
    }
}