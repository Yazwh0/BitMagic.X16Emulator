using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static BitMagic.X16Emulator.Emulator.VeraState;

namespace BitMagic.X16Emulator.Tests.Debugging.Vram;

[TestClass]
public class BIT
{
    [TestMethod]
    public async Task Read_Data0_Abs()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp         ; $810
                bit DATA0   ; $811
                bit DATA0   ; $814
                bit DATA0   ; $817 - break before the read happens
                bit DATA0
                bit DATA0
                stp")
            .Setup(e =>
            {
                e.VramBreakpoints[0x0003] = (byte)VeraBreakpointType.Read;
                e.Vera.Vram.Set(new byte[] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06 });
                e.Vera.Data0_Address = 0x00001;
                e.Vera.Data0_Step = 0x01;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.Pc, 0x817)
            .Is(MemoryAreas.Ram, 0x9f20, 0x03)
            .Is(MemoryAreas.Ram, 0x9f23, 0x03)
            .ResultIs(Emulator.BreakpointSourceType.Vram)
            .AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task Read_Data0_AbsX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp            ; $810
                bit $9f00, x   ; $811
                bit $9f00, x   ; $814
                bit $9f00, x   ; $817 - break before the read happens
                bit $9f00, x
                bit $9f00, x
                stp")
            .Setup(e =>
            {
                e.VramBreakpoints[0x0003] = (byte)VeraBreakpointType.Read;
                e.Vera.Vram.Set(new byte[] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06 });
                e.Vera.Data0_Address = 0x00001;
                e.Vera.Data0_Step = 0x01;
                e.X = 0x23;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.Pc, 0x817)
            .Is(MemoryAreas.Ram, 0x9f20, 0x03)
            .Is(MemoryAreas.Ram, 0x9f23, 0x03)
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
                bit DATA1   ; $811
                bit DATA1   ; $814
                bit DATA1   ; $817 - break before the read happens
                bit DATA1
                bit DATA1
                stp")
            .Setup(e =>
            {
                e.VramBreakpoints[0x0003] = (byte)VeraBreakpointType.Read;
                e.Vera.Vram.Set(new byte[] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06 });
                e.Vera.Data1_Address = 0x00001;
                e.Vera.Data1_Step = 0x01;
                e.Vera.AddrSel = true;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.Pc, 0x817)
            .Is(MemoryAreas.Ram, 0x9f20, 0x03)
            .Is(MemoryAreas.Ram, 0x9f24, 0x03)
            .ResultIs(Emulator.BreakpointSourceType.Vram)
            .AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task Read_Data1_AbsX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp            ; $810
                bit $9f00, x   ; $811
                bit $9f00, x   ; $814
                bit $9f00, x   ; $817 - break before the read happens
                bit $9f00, x
                bit $9f00, x
                stp")
            .Setup(e =>
            {
                e.VramBreakpoints[0x0003] = (byte)VeraBreakpointType.Read;
                e.Vera.Vram.Set(new byte[] { 0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06 });
                e.Vera.Data1_Address = 0x00001;
                e.Vera.Data1_Step = 0x01;
                e.Vera.AddrSel = true;
                e.X = 0x24;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.Pc, 0x817)
            .Is(MemoryAreas.Ram, 0x9f20, 0x03)
            .Is(MemoryAreas.Ram, 0x9f24, 0x03)
            .ResultIs(Emulator.BreakpointSourceType.Vram)
            .AssertNoOtherChanges();
    }
}