using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Via;

[TestClass]
public class Timer1
{
    [TestMethod]
    public async Task Timer1_Count()
    {
        using var emulator = new Emulator();
        emulator.Via.Timer1_Counter = 0x1234;

        await X16TestHelper.Emulate(@"
                .machine CommanderX16R40
                .org $810
                stp",
                emulator);

        Assert.AreEqual(0x34, emulator.Memory[0x9f04]);
        Assert.AreEqual(0x12, emulator.Memory[0x9f05]);
    }

    [TestMethod]
    public async Task Timer1_Latch()
    {
        using var emulator = new Emulator();
        emulator.Via.Timer1_Latch = 0x1234;

        await X16TestHelper.Emulate(@"
                .machine CommanderX16R40
                .org $810
                stp",
                emulator);

        Assert.AreEqual(0x34, emulator.Memory[0x9f06]);
        Assert.AreEqual(0x12, emulator.Memory[0x9f07]);
    }

    [TestMethod]
    public async Task Timer1_Latch_Read()
    {
        using var emulator = new Emulator();
        emulator.Via.Timer1_Latch = 0x1234;

        await X16TestHelper.Emulate(@"
                .machine CommanderX16R40
                .org $810
                lda V_T1L_L
                ldx V_T1L_H
                stp",
                emulator);

        emulator.AssertState(0x34, 0x12);
    }

    [TestMethod]
    public async Task Timer1_Count_Change()
    {
        using var emulator = new Emulator();
        emulator.Via.Timer1_Counter = 0x1234;

        await X16TestHelper.Emulate(@"
                .machine CommanderX16R40
                .org $810
                nop
                stp",
                emulator);

        Assert.AreEqual(0x32, emulator.Memory[0x9f04]); // -2 for nop
        Assert.AreEqual(0x12, emulator.Memory[0x9f05]);
    }

    [TestMethod]
    public async Task Timer1_Count_Check()
    {
        using var emulator = new Emulator();
        emulator.Via.Timer1_Counter = 0x1000;

        await X16TestHelper.Emulate(@"
                .machine CommanderX16R40
                .org $810
                nop
                lda V_T1_L
                ldx V_T1_H
                stp",
                emulator);

        emulator.AssertState(0xfe, 0x0f);
    }

    [TestMethod]
    public async Task Timer1_Count_Write_L()
    {
        using var emulator = new Emulator();
        emulator.Via.Timer1_Counter = 0x1234;
        emulator.A = 0x10;

        await X16TestHelper.Emulate(@"
                .machine CommanderX16R40
                .org $810
                sta V_T1_L
                stp",
                emulator);

        Assert.AreEqual(0x10, emulator.Memory[0x9f06]);

        Assert.AreEqual(0x30, emulator.Memory[0x9f04]); // shouldn't be effected, is 34-4
        Assert.AreEqual(0x12, emulator.Memory[0x9f05]);
    }

    [TestMethod]
    public async Task Timer1_Count_Write_H()
    {
        using var emulator = new Emulator();
        emulator.Via.Timer1_Counter = 0x1234;
        emulator.A = 0xa0;
        emulator.Memory[0x9f0d] = 0x40;                 // set LFR high

        await X16TestHelper.Emulate(@"
                .machine CommanderX16R40
                .org $810
                sta V_T1_H
                stp",
                emulator);

        Assert.AreEqual(0xa0, emulator.Memory[0x9f07]);

        Assert.AreEqual(0xfc, emulator.Memory[0x9f04]); // timer has moved on by 4 ticks from $a000
        Assert.AreEqual(0x9f, emulator.Memory[0x9f05]);

        Assert.AreEqual(0x40, emulator.Memory[0x9f0d]);    // T1's flag, not enabled, so no bit 7

        Assert.IsTrue(emulator.Via.Timer1_Running); // writing to a latch doesn't start timer
    }

    [TestMethod]
    public async Task Timer1_Latch_Write_H()
    {
        using var emulator = new Emulator();
        emulator.Via.Timer1_Counter = 0x1234;
        emulator.A = 0xa0;
        emulator.Memory[0x9f0d] = 0x40;                 // set LFR high

        await X16TestHelper.Emulate(@"
                .machine CommanderX16R40
                .org $810
                sta V_T1L_H
                stp",
                emulator);

        Assert.AreEqual(0xa0, emulator.Memory[0x9f07]);

        Assert.AreEqual(0x30, emulator.Memory[0x9f04]); // timer has moved on by 4 ticks from $1234
        Assert.AreEqual(0x12, emulator.Memory[0x9f05]);

        Assert.AreEqual(0x00, emulator.Memory[0x9f0d]); // LFR should be clear

        Assert.IsFalse(emulator.Via.Timer1_Running); // writing to a latch doesn't start timer
    }

    [TestMethod]
    public async Task Timer1_Interrupt_OneShot()
    {
        using var emulator = new Emulator();
        emulator.Via.Timer1_Counter = 0x1000;
        emulator.Via.Timer1_Latch = 0x1000;
        emulator.Via.Interrupt_Timer1 = true;
        emulator.Via.Timer1_Continous = false;
        emulator.A = 0x10;

        emulator.RomBank[0x3ffe] = 0x00; // VIA1 drives IRQ on the X16
        emulator.RomBank[0x3fff] = 0x09;

        // IRQ is level triggered, so the handler stops rather than return into the same interrupt
        await X16TestHelper.Emulate(@"
                .machine CommanderX16R40
                .org $810
                sta V_T1_H
                wai
                stp
                .org $900
                stp
                ",
                emulator);

        emulator.AssertState(Pc: 0x901);
        Assert.AreEqual(0b11000000, emulator.Memory[0x9f0d]);
        Assert.IsFalse(emulator.Via.Timer1_Running);
        Assert.IsTrue(emulator.Clock > 0x1000);
        Assert.IsTrue(emulator.Via.Interrupt);
    }

    [TestMethod]
    public async Task Timer1_Interrupt_OneShot_ClearIen()
    {
        using var emulator = new Emulator();
        emulator.Via.Timer1_Counter = 0x1000;
        emulator.Via.Timer1_Latch = 0x1000;
        emulator.Via.Interrupt_Timer1 = true;
        emulator.Via.Timer1_Continous = false;
        emulator.A = 0x10;

        emulator.RomBank[0x3ffe] = 0x00; // VIA1 drives IRQ on the X16
        emulator.RomBank[0x3fff] = 0x09;

        await X16TestHelper.Emulate(@"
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
                ",
                emulator);

        Assert.AreEqual(0b01000000, emulator.Memory[0x9f0d]);  // T1's flag, disabled, so no bit 7
        Assert.AreEqual(0b10000000, emulator.Memory[0x9f0e]);
        Assert.IsFalse(emulator.Via.Interrupt);
        Assert.IsFalse(emulator.Via.Timer1_Running);
        Assert.IsTrue(emulator.Clock > 0x1000);
    }

    [TestMethod]
    public async Task Timer1_Interrupt_OneShot_ClearT1Lh()
    {
        using var emulator = new Emulator();
        emulator.Via.Timer1_Counter = 0x1000;
        emulator.Via.Timer1_Latch = 0x1000;
        emulator.Via.Interrupt_Timer1 = true;
        emulator.Via.Timer1_Continous = false;
        emulator.A = 0x10;

        emulator.RomBank[0x3ffe] = 0x00; // VIA1 drives IRQ on the X16
        emulator.RomBank[0x3fff] = 0x09;

        await X16TestHelper.Emulate(@"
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
                ",
                emulator);

        Assert.AreEqual(0b00000000, emulator.Memory[0x9f0d]);
        Assert.AreEqual(0b11000000, emulator.Memory[0x9f0e]);
        Assert.IsFalse(emulator.Via.Interrupt);
        Assert.IsFalse(emulator.Via.Timer1_Running);
        Assert.IsTrue(emulator.Clock > 0x1000);
    }

    [TestMethod]
    public async Task Timer1_Interrupt_OneShot_ClearT1Cl()
    {
        using var emulator = new Emulator();
        emulator.Via.Timer1_Counter = 0x1000;
        emulator.Via.Timer1_Latch = 0x1000;
        emulator.Via.Interrupt_Timer1 = true;
        emulator.Via.Timer1_Continous = false;
        emulator.A = 0x10;

        emulator.RomBank[0x3ffe] = 0x00; // VIA1 drives IRQ on the X16
        emulator.RomBank[0x3fff] = 0x09;

        await X16TestHelper.Emulate(@"
                .machine CommanderX16R40
                .org $810
                sei             ; wai still wakes, but the IRQ isn't taken
                sta V_T1_H
                wai
                lda V_T1_L
                stp
                .org $900
                rti
                ",
                emulator);

        Assert.AreEqual(0b00000000, emulator.Memory[0x9f0d]);
        Assert.AreEqual(0b11000000, emulator.Memory[0x9f0e]);
        Assert.IsFalse(emulator.Via.Interrupt);
        Assert.IsFalse(emulator.Via.Timer1_Running);
        Assert.IsTrue(emulator.Clock > 0x1000);
    }

    [TestMethod]
    public async Task Timer1_Interrupt_Continuous()
    {
        using var emulator = new Emulator();
        emulator.Via.Timer1_Counter = 0x1000;
        emulator.Via.Timer1_Latch = 0x1000;
        emulator.Via.Interrupt_Timer1 = true;
        emulator.Via.Timer1_Continous = true;
        emulator.A = 0x10;

        emulator.RomBank[0x3ffe] = 0x00; // VIA1 drives IRQ on the X16
        emulator.RomBank[0x3fff] = 0x09;

        await X16TestHelper.Emulate(@"
                .machine CommanderX16R40
                .org $810
                sta V_T1_H
                wai
                stp
                .org $900
                stp
                ",
                emulator);

        emulator.AssertState(Pc: 0x901);
        Assert.AreEqual(0b11000000, emulator.Memory[0x9f0d]); // IFR is set
        Assert.IsTrue(emulator.Via.Timer1_Running);
        Assert.IsTrue(emulator.Clock > 0x1000);
        Assert.IsTrue(emulator.Via.Interrupt);
    }
}