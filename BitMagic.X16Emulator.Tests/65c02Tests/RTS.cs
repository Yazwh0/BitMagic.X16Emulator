using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class RTS
{
    [TestMethod]
    public async Task Rts()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jsr test
                stp
                .org $850
                .test:
                rts
                ")
            .Setup(e => e.StackPointer = 0x1ff)
            .Run();

        // Stack -- doesn't get cleared
        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0x20)
            .Is(MemoryAreas.Ram, 0x1fe, [0x12, 0x08])
            .Is(Registers.A, 0x00)
            .Is(Registers.Sp, 0x1ff)
            .Flags()
            .StoppedAt(0x814, cycles: 6+6)
            .AssertNoOtherChangesExceptIo();
    }
}