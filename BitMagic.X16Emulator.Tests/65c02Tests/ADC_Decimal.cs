using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class ADC_Decimal
{
    [TestMethod]
    public async Task Imm()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc #$03
                stp")
            .Setup(e =>
            {
                e.A = 0x02;
                e.Decimal = true;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x69, 0x03])
            .Is(Registers.A, 0x05)
            .Flags(CpuFlags.Decimal)
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_ToZero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc #$03
                stp")
            .Setup(e =>
            {
                e.A = 0x97;
                e.Decimal = true;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x69, 0x03])
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero, CpuFlags.Carry, CpuFlags.Decimal)
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task To_Overflow()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                adc #$03
                stp")
            .Setup(e =>
            {
                e.A = 0x98;
                e.Decimal = true;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0x69, 0x03])
            .Is(Registers.A, 0x01)
            .Flags(CpuFlags.Carry, CpuFlags.Decimal)
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

}