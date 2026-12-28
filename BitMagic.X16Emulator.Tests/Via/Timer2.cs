using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Via;

[TestClass]
public class Timer2
{

    [TestMethod]
    public async Task Timer2_Count()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Via.Timer2_Counter = 0x1234;
                e.Via.Timer2_Latch = 0x1234;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x34, emulator.Memory[0x9f08]);
        Assert.AreEqual(0x12, emulator.Memory[0x9f09]);
        Assert.AreEqual(0x1234, emulator.Via.Timer2_Counter);
    }

    [TestMethod]
    public async Task Timer2_Count_Change()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                nop
                stp")
            .Setup(e =>
            {
                e.Via.Timer2_Counter = 0x1234;
                e.Via.Timer2_Latch = 0x1234;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x32, emulator.Memory[0x9f08]); // -2 for nop
        Assert.AreEqual(0x12, emulator.Memory[0x9f09]);
        Assert.AreEqual(0x1232, emulator.Via.Timer2_Counter);
    }

    [TestMethod]
    public async Task Timer2_Count_Check()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                nop
                lda V_T2_L
                ldx V_T2_H
                stp")
            .Setup(e =>
            {
                e.Via.Timer2_Counter = 0x1000;
                e.Via.Timer2_Latch = 0x1000;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0xfe)
            .Is(Registers.X, 0x0f)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Timer2_Pulse()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                nop
                stp")
            .Setup(e =>
            {
                e.Via.Timer2_Counter = 0x1234;
                e.Via.Timer2_Latch = 0x1234;
                e.Via.Timer2_PulseCount = true;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x34, emulator.Memory[0x9f08]);
        Assert.AreEqual(0x12, emulator.Memory[0x9f09]);
        Assert.AreEqual(0x1234, emulator.Via.Timer2_Counter);
    }

    [TestMethod]
    public async Task Timer2_LatchSet()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                nop
                sta V_T2_L
                stx V_T2_H
                stp")
            .Setup(e =>
            {
                e.Via.Timer2_Counter = 0xeeee;
                e.Via.Timer2_Latch = 0xeeee;
                e.A = 0x34;
                e.X = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x1234 - 4, emulator.Via.Timer2_Counter); // -4 for the stx, but this value is wrong
        Assert.IsTrue(emulator.Via.Timer2_Running);
    }

    [TestMethod]
    public async Task Timer2_Interrupt_OneShot()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta V_T2_H
                wai
                stp
                .org $900
                stp
                ")
            .Setup(e =>
            {
                e.Via.Timer2_Counter = 0x1000;
                e.Via.Timer2_Latch = 0x1000;
                e.Via.Interrupt_Timer2 = true;
                e.A = 0x10;

                e.RomBank[0x3ffe] = 0x00; // VIA1 drives IRQ on the X16
                e.RomBank[0x3fff] = 0x09;
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x9f0d, 0b10100000)
            .Is(MemoryAreas.Ram, 0x01fb, [0x20, 0x14, 0x08]) // the flags and PC
            .Is(Registers.Sp, 0x1fa)
            .Flags(CpuFlags.InterruptDisable)
            .StoppedAt(0x901)
            .AssertNoOtherChangesExceptIo();

        Assert.IsTrue(emulator.Clock > 0x1000);
        Assert.IsFalse(emulator.Via.Timer2_Running);
    }
}