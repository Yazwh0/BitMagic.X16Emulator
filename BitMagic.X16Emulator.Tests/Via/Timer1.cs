using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Via;

[TestClass]
public class Timer1
{
    [TestMethod]
    public async Task Timer1_Count()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Via.Timer1_Counter = 0x1234)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x34, emulator.Memory[0x9f04]);
        Assert.AreEqual(0x12, emulator.Memory[0x9f05]);
    }

    [TestMethod]
    public async Task Timer1_Latch()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e => e.Via.Timer1_Latch = 0x1234)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x34, emulator.Memory[0x9f06]);
        Assert.AreEqual(0x12, emulator.Memory[0x9f07]);
    }

    [TestMethod]
    public async Task Timer1_Latch_Read()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda V_T1L_L
                ldx V_T1L_H
                stp")
            .Setup(e => e.Via.Timer1_Latch = 0x1234)
            .Run();

        run.Compare()
            .Is(Registers.A, 0x34)
            .Is(Registers.X, 0x12)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Timer1_Count_Change()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                nop
                stp")
            .Setup(e => e.Via.Timer1_Counter = 0x1234)
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x32, emulator.Memory[0x9f04]); // -2 for nop
        Assert.AreEqual(0x12, emulator.Memory[0x9f05]);
    }

    [TestMethod]
    public async Task Timer1_Count_Check()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                nop
                lda V_T1_L
                ldx V_T1_H
                stp")
            .Setup(e => e.Via.Timer1_Counter = 0x1000)
            .Run();

        run.Compare()
            .Is(Registers.A, 0xfe)
            .Is(Registers.X, 0x0f)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Timer1_Count_Write_L()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta V_T1_L
                stp")
            .Setup(e =>
            {
                e.Via.Timer1_Counter = 0x1234;
                e.A = 0x10;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x10, emulator.Memory[0x9f06]);

        Assert.AreEqual(0x30, emulator.Memory[0x9f04]); // shouldn't be effected, is 34-4
        Assert.AreEqual(0x12, emulator.Memory[0x9f05]);
    }

    [TestMethod]
    public async Task Timer1_Count_Write_H()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta V_T1_H
                stp")
            .Setup(e =>
            {
                e.Via.Timer1_Counter = 0x1234;
                e.A = 0xa0;
                e.Memory[0x9f0d] = 0x40;                 // set LFR high
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0xa0, emulator.Memory[0x9f07]);

        Assert.AreEqual(0xfc, emulator.Memory[0x9f04]); // timer has moved on by 4 ticks from $a000
        Assert.AreEqual(0x9f, emulator.Memory[0x9f05]);

        Assert.AreEqual(0x40, emulator.Memory[0x9f0d]);    // T1's flag, not enabled, so no bit 7

        Assert.IsTrue(emulator.Via.Timer1_Running); // writing to a latch doesn't start timer
    }

    [TestMethod]
    public async Task Timer1_Latch_Write_H()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta V_T1L_H
                stp")
            .Setup(e =>
            {
                e.Via.Timer1_Counter = 0x1234;
                e.A = 0xa0;
                e.Memory[0x9f0d] = 0x40;                 // set LFR high
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0xa0, emulator.Memory[0x9f07]);

        Assert.AreEqual(0x30, emulator.Memory[0x9f04]); // timer has moved on by 4 ticks from $1234
        Assert.AreEqual(0x12, emulator.Memory[0x9f05]);

        Assert.AreEqual(0x00, emulator.Memory[0x9f0d]); // LFR should be clear

        Assert.IsFalse(emulator.Via.Timer1_Running); // writing to a latch doesn't start timer
    }

    [TestMethod]
    public async Task Timer1_Interrupt_OneShot()
    {
        // IRQ is level triggered, so the handler stops rather than return into the same interrupt
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta V_T1_H
                wai
                stp
                .org $900
                stp
                ")
            .Setup(e =>
            {
                e.Via.Timer1_Counter = 0x1000;
                e.Via.Timer1_Latch = 0x1000;
                e.Via.Interrupt_Timer1 = true;
                e.Via.Timer1_Continous = false;
                e.A = 0x10;

                e.RomBank[0x3ffe] = 0x00; // VIA1 drives IRQ on the X16
                e.RomBank[0x3fff] = 0x09;
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x9f0d, 0b11000000)
            .Is(MemoryAreas.Ram, 0x01fb, [0x20, 0x14, 0x08]) // the flags and PC
            .Is(Registers.Sp, 0x1fa)
            .Flags(CpuFlags.InterruptDisable)
            .StoppedAt(0x901)
            .AssertNoOtherChangesExceptIo();

        Assert.IsFalse(emulator.Via.Timer1_Running);
        Assert.IsTrue(emulator.Clock > 0x1000);
        Assert.IsTrue(emulator.Via.Interrupt);
    }

    [TestMethod]
    public async Task Timer1_Interrupt_OneShot_ClearIen()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sei
                sta V_T1_H
                wai
                lda #$40
                sta V_IER
                stp
                .org $900
                rti
                ")
            .Setup(e =>
            {
                e.Via.Timer1_Counter = 0x1000;
                e.Via.Timer1_Latch = 0x1000;
                e.Via.Interrupt_Timer1 = true;
                e.Via.Timer1_Continous = false;
                e.A = 0x10;

                e.RomBank[0x3ffe] = 0x00; // VIA1 drives IRQ on the X16
                e.RomBank[0x3fff] = 0x09;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0b01000000, emulator.Memory[0x9f0d]);  // T1's flag, disabled, so no bit 7
        Assert.AreEqual(0b10000000, emulator.Memory[0x9f0e]);
        Assert.IsFalse(emulator.Via.Interrupt);
        Assert.IsFalse(emulator.Via.Timer1_Running);
        Assert.IsTrue(emulator.Clock > 0x1000);
    }

    [TestMethod]
    public async Task Timer1_Interrupt_OneShot_ClearT1Lh()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sei
                sta V_T1_H
                wai
                lda #$ff
                sta V_T1L_H
                stp
                .org $900
                rti
                ")
            .Setup(e =>
            {
                e.Via.Timer1_Counter = 0x1000;
                e.Via.Timer1_Latch = 0x1000;
                e.Via.Interrupt_Timer1 = true;
                e.Via.Timer1_Continous = false;
                e.A = 0x10;

                e.RomBank[0x3ffe] = 0x00; // VIA1 drives IRQ on the X16
                e.RomBank[0x3fff] = 0x09;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0b00000000, emulator.Memory[0x9f0d]);
        Assert.AreEqual(0b11000000, emulator.Memory[0x9f0e]);
        Assert.IsFalse(emulator.Via.Interrupt);
        Assert.IsFalse(emulator.Via.Timer1_Running);
        Assert.IsTrue(emulator.Clock > 0x1000);
    }

    [TestMethod]
    public async Task Timer1_Interrupt_OneShot_ClearT1Cl()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sei             ; wai still wakes, but the IRQ isn't taken
                sta V_T1_H
                wai
                lda V_T1_L
                stp
                .org $900
                rti
                ")
            .Setup(e =>
            {
                e.Via.Timer1_Counter = 0x1000;
                e.Via.Timer1_Latch = 0x1000;
                e.Via.Interrupt_Timer1 = true;
                e.Via.Timer1_Continous = false;
                e.A = 0x10;

                e.RomBank[0x3ffe] = 0x00; // VIA1 drives IRQ on the X16
                e.RomBank[0x3fff] = 0x09;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0b00000000, emulator.Memory[0x9f0d]);
        Assert.AreEqual(0b11000000, emulator.Memory[0x9f0e]);
        Assert.IsFalse(emulator.Via.Interrupt);
        Assert.IsFalse(emulator.Via.Timer1_Running);
        Assert.IsTrue(emulator.Clock > 0x1000);
    }

    [TestMethod]
    public async Task Timer1_Interrupt_Continuous()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta V_T1_H
                wai
                stp
                .org $900
                stp
                ")
            .Setup(e =>
            {
                e.Via.Timer1_Counter = 0x1000;
                e.Via.Timer1_Latch = 0x1000;
                e.Via.Interrupt_Timer1 = true;
                e.Via.Timer1_Continous = true;
                e.A = 0x10;

                e.RomBank[0x3ffe] = 0x00; // VIA1 drives IRQ on the X16
                e.RomBank[0x3fff] = 0x09;
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x9f0d, 0b11000000) // IFR is set
            .Is(MemoryAreas.Ram, 0x01fb, [0x20, 0x14, 0x08]) // the flags and PC
            .Is(Registers.Sp, 0x1fa)
            .Flags(CpuFlags.InterruptDisable)
            .StoppedAt(0x901)
            .AssertNoOtherChangesExceptIo();

        Assert.IsTrue(emulator.Via.Timer1_Running);
        Assert.IsTrue(emulator.Clock > 0x1000);
        Assert.IsTrue(emulator.Via.Interrupt);
    }
}