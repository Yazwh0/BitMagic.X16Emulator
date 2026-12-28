using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class CPY_Data0
{
    [TestMethod]
    public async Task Abs_Step0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cpy DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.Y = 0xee;
            })
            .Run();

        run.Compare()
            .Data0(0x00000, step: 0, reads: 0xee)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Step1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cpy DATA0
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 1;
                e.Vera.Data0_Address = 0x0000;
                e.Vera.Vram[0x0000] = 0xee;
                e.Vera.Vram[0x0001] = 0xff;
                e.Y = 0xee;
            })
            .Run();

        run.Compare()
            .Data0(0x00001, step: 1, reads: 0xff)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .AssertNoOtherChangesExceptIo();
    }
}