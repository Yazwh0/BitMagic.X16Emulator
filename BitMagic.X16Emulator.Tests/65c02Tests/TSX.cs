using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class TSX
{
    [TestMethod]
    public async Task Tsx_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tsx
                stp")
            .Setup(e =>
            {
                e.StackPointer = 0x1ff;
                e.X = 0x10;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xba)
            .Is(Registers.A, 0x00)
            .Is(Registers.X, 0xff)
            .Is(Registers.Sp, 0x1ff)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Tsx_PreserveFlags()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tsx
                stp")
            .Setup(e =>
            {
                e.StackPointer = 0x112;
                e.X = 0x10;
                e.Carry = true;
                e.Decimal = true;
                e.InterruptDisable = true;
                e.Overflow = true;
            })
            .Run();

        run.Compare()
            .Is(Registers.X, 0x12)
            .Flags(CpuFlags.Overflow, CpuFlags.Carry, CpuFlags.InterruptDisable, CpuFlags.Decimal)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Txs_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                tsx
                stp")
            .Setup(e =>
            {
                e.StackPointer = 0x100;
                e.X = 0x10;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xba)
            .Is(Registers.A, 0x00)
            .Is(Registers.X, 0x00)
            .Is(Registers.Sp, 0x100)
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }
}