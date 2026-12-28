using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Core;

[TestClass]
public class RomBank
{
    [TestMethod]
    public async Task Read()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #$01
                sta $01
                ldx $c000
                stp")
            .Setup(e => e.RomBank[0x4000] = 0xff)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x0001, 0x01)
            .Is(Registers.X, 0xff)
            .Is(Registers.A, 0x01)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Read_253()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #$fd
                sta $01
                ldx $c000
                stp")
            .Setup(e => e.RomBank[0x4000 * 0xfd] = 0xff)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x0001, 0xfd)
            .Is(Registers.X, 0xff)
            .Is(Registers.A, 0xfd)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Read_254()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #$fe
                sta $01
                ldx $c000
                stp")
            .Setup(e => e.RomBank[0x4000 * 0xfe] = 0xff)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x0001, 0xfe)
            .Is(Registers.X, 0xff)
            .Is(Registers.A, 0xfe)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Read_255()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #$ff
                sta $01
                ldx $c000
                stp")
            .Setup(e => e.RomBank[0x4000 * 0xff] = 0xff)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x0001, 0xff)
            .Is(Registers.X, 0xff)
            .Is(Registers.A, 0xff)
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();
    }
}