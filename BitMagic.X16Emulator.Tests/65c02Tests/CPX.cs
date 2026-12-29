using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class CPX
{
    [TestMethod]
    public async Task Imm_Equal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cpx #$10
                stp")
            .Setup(e => e.X = 0x10)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xe0, 0x10])
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_LessThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cpx #$20
                stp")
            .Setup(e => e.X = 0x10)
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Imm_GreaterThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cpx #$05
                stp")
            .Setup(e => e.X = 0x10)
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_Equal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cpx $1234
                stp")
            .Setup(e =>
            {
                e.X = 0x10;
                e.Memory[0x1234] = 0x10;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xec, 0x34, 0x12])
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_LessThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cpx $1234
                stp")
            .Setup(e =>
            {
                e.X = 0x10;
                e.Memory[0x1234] = 0x20;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Abs_GreaterThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cpx $1234
                stp")
            .Setup(e =>
            {
                e.X = 0x10;
                e.Memory[0x1234] = 0x05;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x814, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_Equal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cpx $12
                stp")
            .Setup(e =>
            {
                e.X = 0x10;
                e.Memory[0x12] = 0x10;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, [0xe4, 0x12])
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Zero, CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_LessThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cpx $12
                stp")
            .Setup(e =>
            {
                e.X = 0x10;
                e.Memory[0x12] = 0x20;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Negative)
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Zp_GreaterThan()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                cpx $12
                stp")
            .Setup(e =>
            {
                e.X = 0x10;
                e.Memory[0x12] = 0x05;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x00)
            .Flags(CpuFlags.Carry)
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }
}