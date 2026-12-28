using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class TXS
{
    [TestMethod]
    public async Task Txs()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                txs
                stp")
            .Setup(e => e.X = 2)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x9a)
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x102)
            .Flags()
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Txs_NoFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                txs
                stp")
            .Setup(e =>
            {
                e.X = 2;
                e.Zero = true;
                e.Negative = true;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x9a)
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x102)
            .Flags(CpuFlags.Zero, CpuFlags.Negative)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }
}