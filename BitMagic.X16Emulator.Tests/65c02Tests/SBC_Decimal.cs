using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class SBC_Decimal
{
    [TestMethod]
    public async Task Imm()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc #$02
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Carry = true;
                e.Decimal = true;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xe9, 0x02])
            .Is(Registers.A, 0x01)
            .Flags(CpuFlags.Carry, CpuFlags.Decimal)
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_ToZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc #$03
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Carry = true;
                e.Decimal = true;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xe9, 0x03])
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero, CpuFlags.Carry, CpuFlags.Decimal)
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_Overflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sbc #$04
                stp")
            .Setup(e =>
            {
                e.A = 0x03;
                e.Carry = true;
                e.Decimal = true;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xe9, 0x04])
            .Is(Registers.A, 0x99)
            .Flags(CpuFlags.Negative, CpuFlags.Decimal)
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }
}