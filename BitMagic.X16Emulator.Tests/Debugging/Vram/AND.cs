using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static BitMagic.X16Emulator.Emulator.VeraState;

namespace BitMagic.X16Emulator.Tests.Debugging.Vram;

[TestClass]
public class AND
{
    [TestMethod]
    public async Task Read_Data0_Abs()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp         ; $810
                and DATA0   ; $811
                and DATA0   ; $814
                and DATA0   ; $817 - break before the read happens
                and DATA0
                and DATA0
                stp")
            .Setup(e =>
            {
                e.VramBreakpoints[0x0003] = (byte)VeraBreakpointType.Read;
                e.Vera.Vram.Set(new byte[] { 0x10, 0x11, 0x13, 0x17, 0x14, 0x1f, 0x3f });
                e.Vera.Data0_Address = 0x00001;
                e.Vera.Data0_Step = 0x01;
                e.A = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.Pc, 0x817)
            .Is(Registers.A, 0x01)
            .Is(MemoryAreas.Ram, 0x9f20, 0x03)
            .Is(MemoryAreas.Ram, 0x9f23, 0x17)
            .ResultIs(Emulator.BreakpointSourceType.Vram)
            .AssertNoOtherChanges();
    }

    public async Task Read_Data0_Lda_X()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp            ; $810
                and $9f00, x   ; $811
                and $9f00, x   ; $814
                and $9f00, x   ; $817 - break before the read happens
                and $9f00, x
                and $9f00, x
                stp")
            .Setup(e =>
            {
                e.VramBreakpoints[0x0003] = (byte)VeraBreakpointType.Read;
                e.Vera.Vram.Set(new byte[] { 0x10, 0x11, 0x13, 0x17, 0x14, 0x1f, 0x3f });
                e.Vera.Data0_Address = 0x00001;
                e.Vera.Data0_Step = 0x01;
                e.X = 0x23;
                e.A = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.Pc, 0x817)
            .Is(Registers.A, 0x01)
            .Is(MemoryAreas.Ram, 0x9f20, 0x03)
            .Is(MemoryAreas.Ram, 0x9f23, 0x17)
            .ResultIs(Emulator.BreakpointSourceType.Vram)
            .AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task Read_Data0_Lda_Y()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp            ; $810
                and $9f00, y   ; $811
                and $9f00, y   ; $814
                and $9f00, y   ; $817 - break before the read happens
                and $9f00, y
                and $9f00, y
                stp")
            .Setup(e =>
            {
                e.VramBreakpoints[0x0003] = (byte)VeraBreakpointType.Read;
                e.Vera.Vram.Set(new byte[] { 0x10, 0x11, 0x13, 0x17, 0x14, 0x1f, 0x3f });
                e.Vera.Data0_Address = 0x00001;
                e.Vera.Data0_Step = 0x01;
                e.Y = 0x23;
                e.A = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.Pc, 0x817)
            .Is(Registers.A, 0x01)
            .Is(MemoryAreas.Ram, 0x9f20, 0x03)
            .Is(MemoryAreas.Ram, 0x9f23, 0x17)
            .ResultIs(Emulator.BreakpointSourceType.Vram)
            .AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task Read_Data0_Ind()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp         ; $810
                and ($10)   ; $811
                and ($10)   ; $813
                and ($10)   ; $815 - break before the read happens
                and ($10)
                and ($10)
                stp")
            .Setup(e =>
            {
                e.VramBreakpoints[0x0003] = (byte)VeraBreakpointType.Read;
                e.Vera.Vram.Set(new byte[] { 0x10, 0x11, 0x13, 0x17, 0x14, 0x1f, 0x3f });
                e.Memory.Set(new byte[] { 0x23, 0x9f }, 0x10);
                e.Vera.Data0_Address = 0x00001;
                e.Vera.Data0_Step = 0x01;
                e.A = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.Pc, 0x815)
            .Is(Registers.A, 0x01)
            .Is(MemoryAreas.Ram, 0x9f20, 0x03)
            .Is(MemoryAreas.Ram, 0x9f23, 0x17)
            .ResultIs(Emulator.BreakpointSourceType.Vram)
            .AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task Read_Data0_XInd()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp            ; $810
                and ($0a, x)   ; $811
                and ($0a, x)   ; $813
                and ($0a, x)   ; $815 - break before the read happens
                and ($0a, x)
                and ($0a, x)
                stp")
            .Setup(e =>
            {
                e.VramBreakpoints[0x0003] = (byte)VeraBreakpointType.Read;
                e.Vera.Vram.Set(new byte[] { 0x10, 0x11, 0x13, 0x17, 0x14, 0x1f, 0x3f });
                e.Memory.Set(new byte[] { 0x23, 0x9f }, 0x10);
                e.Vera.Data0_Address = 0x00001;
                e.Vera.Data0_Step = 0x01;
                e.X = 0x06;
                e.A = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.Pc, 0x815)
            .Is(Registers.A, 0x01)
            .Is(MemoryAreas.Ram, 0x9f20, 0x03)
            .Is(MemoryAreas.Ram, 0x9f23, 0x17)
            .ResultIs(Emulator.BreakpointSourceType.Vram)
            .AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task Read_Data0_YInd()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp            ; $810
                and ($10), y   ; $811
                and ($10), y   ; $813
                and ($10), y   ; $815 - break before the read happens
                and ($10), y
                and ($10), y
                stp")
            .Setup(e =>
            {
                e.VramBreakpoints[0x0003] = (byte)VeraBreakpointType.Read;
                e.Vera.Vram.Set(new byte[] { 0x10, 0x11, 0x13, 0x17, 0x14, 0x1f, 0x3f });
                e.Memory.Set(new byte[] { 0x20, 0x9f }, 0x10);
                e.Vera.Data0_Address = 0x00001;
                e.Vera.Data0_Step = 0x01;
                e.Y = 0x03;
                e.A = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.Pc, 0x815)
            .Is(Registers.A, 0x01)
            .Is(MemoryAreas.Ram, 0x9f20, 0x03)
            .Is(MemoryAreas.Ram, 0x9f23, 0x17)
            .ResultIs(Emulator.BreakpointSourceType.Vram)
            .AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task Read_Data1_Abs()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp         ; $810
                and DATA1   ; $811
                and DATA1   ; $814
                and DATA1   ; $817 - break before the read happens
                and DATA1
                and DATA1
                stp")
            .Setup(e =>
            {
                e.VramBreakpoints[0x0003] = (byte)VeraBreakpointType.Read;
                e.Vera.Vram.Set(new byte[] { 0x10, 0x11, 0x13, 0x17, 0x14, 0x1f, 0x3f });
                e.Vera.Data1_Address = 0x00001;
                e.Vera.Data1_Step = 0x01;
                e.Vera.AddrSel = true;
                e.A = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.Pc, 0x817)
            .Is(Registers.A, 0x01)
            .Is(MemoryAreas.Ram, 0x9f20, 0x03)
            .Is(MemoryAreas.Ram, 0x9f24, 0x17)
            .ResultIs(Emulator.BreakpointSourceType.Vram)
            .AssertNoOtherChanges();
    }

    public async Task Read_Data1_Lda_X()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp            ; $810
                and $9f00, x   ; $811
                and $9f00, x   ; $814
                and $9f00, x   ; $817 - break before the read happens
                and $9f00, x
                and $9f00, x
                stp")
            .Setup(e =>
            {
                e.VramBreakpoints[0x0003] = (byte)VeraBreakpointType.Read;
                e.Vera.Vram.Set(new byte[] { 0x10, 0x11, 0x13, 0x17, 0x14, 0x1f, 0x3f });
                e.Vera.Data1_Address = 0x00001;
                e.Vera.Data1_Step = 0x01;
                e.Vera.AddrSel = true;
                e.X = 0x24;
                e.A = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.Pc, 0x817)
            .Is(Registers.A, 0x01)
            .Is(MemoryAreas.Ram, 0x9f20, 0x03)
            .Is(MemoryAreas.Ram, 0x9f24, 0x17)
            .ResultIs(Emulator.BreakpointSourceType.Vram)
            .AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task Read_Data1_Lda_Y()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp            ; $810
                and $9f00, y   ; $811
                and $9f00, y   ; $814
                and $9f00, y   ; $817 - break before the read happens
                and $9f00, y
                and $9f00, y
                stp")
            .Setup(e =>
            {
                e.VramBreakpoints[0x0003] = (byte)VeraBreakpointType.Read;
                e.Vera.Vram.Set(new byte[] { 0x10, 0x11, 0x13, 0x17, 0x14, 0x1f, 0x3f });
                e.Vera.Data1_Address = 0x00001;
                e.Vera.Data1_Step = 0x01;
                e.Vera.AddrSel = true;
                e.Y = 0x24;
                e.A = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.Pc, 0x817)
            .Is(Registers.A, 0x01)
            .Is(MemoryAreas.Ram, 0x9f20, 0x03)
            .Is(MemoryAreas.Ram, 0x9f24, 0x17)
            .ResultIs(Emulator.BreakpointSourceType.Vram)
            .AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task Read_Data1_Ind()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp         ; $810
                and ($10)   ; $811
                and ($10)   ; $813
                and ($10)   ; $815 - break before the read happens
                and ($10)
                and ($10)
                stp")
            .Setup(e =>
            {
                e.VramBreakpoints[0x0003] = (byte)VeraBreakpointType.Read;
                e.Vera.Vram.Set(new byte[] { 0x10, 0x11, 0x13, 0x17, 0x14, 0x1f, 0x3f });
                e.Memory.Set(new byte[] { 0x24, 0x9f }, 0x10);
                e.Vera.Data1_Address = 0x00001;
                e.Vera.Data1_Step = 0x01;
                e.Vera.AddrSel = true;
                e.A = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.Pc, 0x815)
            .Is(Registers.A, 0x01)
            .Is(MemoryAreas.Ram, 0x9f20, 0x03)
            .Is(MemoryAreas.Ram, 0x9f24, 0x17)
            .ResultIs(Emulator.BreakpointSourceType.Vram)
            .AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task Read_Data1_XInd()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp            ; $810
                and ($0a, x)   ; $811
                and ($0a, x)   ; $813
                and ($0a, x)   ; $815 - break before the read happens
                and ($0a, x)
                and ($0a, x)
                stp")
            .Setup(e =>
            {
                e.VramBreakpoints[0x0003] = (byte)VeraBreakpointType.Read;
                e.Vera.Vram.Set(new byte[] { 0x10, 0x11, 0x13, 0x17, 0x14, 0x1f, 0x3f });
                e.Memory.Set(new byte[] { 0x24, 0x9f }, 0x10);
                e.Vera.Data1_Address = 0x00001;
                e.Vera.Data1_Step = 0x01;
                e.Vera.AddrSel = true;
                e.X = 0x06;
                e.A = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.Pc, 0x815)
            .Is(Registers.A, 0x01)
            .Is(MemoryAreas.Ram, 0x9f20, 0x03)
            .Is(MemoryAreas.Ram, 0x9f24, 0x17)
            .ResultIs(Emulator.BreakpointSourceType.Vram)
            .AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task Read_Data1_YInd()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp            ; $810
                and ($10), y   ; $811
                and ($10), y   ; $813
                and ($10), y   ; $815 - break before the read happens
                and ($10), y
                and ($10), y
                stp")
            .Setup(e =>
            {
                e.VramBreakpoints[0x0003] = (byte)VeraBreakpointType.Read;
                e.Vera.Vram.Set(new byte[] { 0x10, 0x11, 0x13, 0x17, 0x14, 0x1f, 0x3f });
                e.Memory.Set(new byte[] { 0x20, 0x9f }, 0x10);
                e.Vera.Data1_Address = 0x00001;
                e.Vera.Data1_Step = 0x01;
                e.Vera.AddrSel = true;
                e.Y = 0x04;
                e.A = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.Pc, 0x815)
            .Is(Registers.A, 0x01)
            .Is(MemoryAreas.Ram, 0x9f20, 0x03)
            .Is(MemoryAreas.Ram, 0x9f24, 0x17)
            .ResultIs(Emulator.BreakpointSourceType.Vram)
            .AssertNoOtherChanges();
    }
}