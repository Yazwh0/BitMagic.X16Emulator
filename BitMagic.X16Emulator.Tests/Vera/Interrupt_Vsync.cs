using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class Interrupt_Vsync
{
    private const int VSYNC = 0x01;
    private const int LINE = 0x02;
    private const int AFLOW = 0x08;

    // The LINE flag is set whenever the beam reaches IRQLINE (0 by default), whether or not the line interrupt is
    // enabled: IEN only decides if the flag raises an IRQ. So a test that runs past line 0 sees it set.

    [TestMethod]
    public async Task Hit()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                sta IEN
                ldy #$ff
        .y_loop:
                ldx #$ff
        .x_loop:
                dex
                bne x_loop
                dey
                bne y_loop                

                stp
                .org $900
                stp")
            .Setup(e =>
            {
                e.InterruptHit = InterruptSource.None;
                e.InterruptMask = InterruptSource.None;

                e.RomBank[0x3ffe] = 0x00;
                e.RomBank[0x3fff] = 0x09;
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x9F27, VSYNC + AFLOW)
            .Is(Registers.A, 0x01)
            .Is(Registers.Sp, 0x1fa)
            .Flags(CpuFlags.InterruptDisable)
            .StoppedAt(0x901)
            .CanChange(Registers.X)
            .CanChange(Registers.Y)
            .CanChange(MemoryAreas.Ram, 0x01fb, 0x01fd) // the flags and PC, from wherever it was
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual(true, emulator.Vera.Interrupt_Vsync_Hit);
        Assert.AreEqual(false, emulator.Vera.Interrupt_Line_Hit);
        Assert.AreEqual(false, emulator.Vera.Interrupt_SpCol_Hit);
        Assert.IsTrue(emulator.Vera.Beam_X <= 31);      // not 0 as the interrupt has to process + stp
        Assert.AreEqual(480, emulator.Vera.Beam_Y);     // will be on line 480
    }

    [TestMethod]
    public async Task Hit_Disabled()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sei
                lda #01
                sta IEN
                ldy #$ff
        .y_loop:
                ldx #$ff
        .x_loop:
                dex
                bne x_loop
                dey
                bne y_loop                

                stp
                .org $900
                stp")
            .Setup(e =>
            {
                e.InterruptHit = InterruptSource.None;
                e.InterruptMask = InterruptSource.None;

                e.RomBank[0x3ffe] = 0x00;
                e.RomBank[0x3fff] = 0x09;
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x9F27, VSYNC + LINE + AFLOW)
            .Is(Registers.A, 0x01)
            .Flags(CpuFlags.Zero, CpuFlags.InterruptDisable)
            .StoppedAt(0x821)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual(true, emulator.Vera.Interrupt_Vsync_Hit);
        Assert.AreEqual(true, emulator.Vera.Interrupt_Line_Hit);
        Assert.AreEqual(false, emulator.Vera.Interrupt_SpCol_Hit);
    }

    [TestMethod]
    public async Task Hit_Reset()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                sta IEN
                ldy #$ff
        .y_loop:
                ldx #$ff
        .x_loop:
                dex
                bne x_loop
                dey
                bne y_loop                

                stp
                .org $900
                lda #01
                sta ISR
                stp")
            .Setup(e =>
            {
                e.InterruptHit = InterruptSource.None;
                e.InterruptMask = InterruptSource.None;

                e.RomBank[0x3ffe] = 0x00;
                e.RomBank[0x3fff] = 0x09;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(false, emulator.Vera.Interrupt_Vsync_Hit);
        Assert.AreEqual(false, emulator.Vera.Interrupt_Line_Hit);
        Assert.AreEqual(false, emulator.Vera.Interrupt_SpCol_Hit);
        Assert.AreEqual(AFLOW, emulator.Memory[0x9F27]);
        Assert.IsFalse(emulator.Interrupt);
    }


    [TestMethod]
    public async Task Hit_SetIen()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                sta IEN
                ldy #$ff
        .y_loop:
                ldx #$ff
        .x_loop:
                dex
                bne x_loop
                dey
                bne y_loop                

                stp
                .org $900
                stz IEN
                stp")
            .Setup(e =>
            {
                e.InterruptHit = InterruptSource.None;
                e.InterruptMask = InterruptSource.None;

                e.RomBank[0x3ffe] = 0x00;
                e.RomBank[0x3fff] = 0x09;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(true, emulator.Vera.Interrupt_Vsync_Hit);
        Assert.AreEqual(false, emulator.Vera.Interrupt_Line_Hit);
        Assert.AreEqual(false, emulator.Vera.Interrupt_SpCol_Hit);
        Assert.AreEqual(VSYNC + AFLOW, emulator.Memory[0x9F27]);
        Assert.IsFalse(emulator.Interrupt);
    }

    [TestMethod]
    public async Task Hit_SetIen_Return()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                sta IEN
                ldy #$ff
        .y_loop:
                ldx #$ff
        .x_loop:
                dex
                bne x_loop
                dey
                bne y_loop                

                stp
        .org $900
                lda #$ab
                stz IEN
                rti")
            .Setup(e =>
            {
                e.InterruptHit = InterruptSource.None;
                e.InterruptMask = InterruptSource.None;

                e.RomBank[0x3ffe] = 0x00;
                e.RomBank[0x3fff] = 0x09;
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x9F27, VSYNC + LINE + AFLOW)
            .Is(Registers.A, 0xab)
            .Flags(CpuFlags.Zero)
            .CanChange(MemoryAreas.Ram, 0x01fb, 0x01fd) // the flags and PC, from wherever it was
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual(true, emulator.Vera.Interrupt_Vsync_Hit);
        Assert.AreEqual(true, emulator.Vera.Interrupt_Line_Hit);
        Assert.AreEqual(false, emulator.Vera.Interrupt_SpCol_Hit);
        Assert.IsFalse(emulator.Interrupt);
    }

    [TestMethod]
    public async Task Hit_SetIen_Return_ReEnable()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                sta IEN
                ldy #$ff
        .y_loop:
                ldx #$ff
        .x_loop:
                dex
                bne x_loop
                dey
                bne y_loop                
            
                lda #01
                sta IEN

                stp
        .org $900
                lda #$ab
                stz IEN
                rti")
            .Setup(e =>
            {
                e.InterruptHit = InterruptSource.None;
                e.InterruptMask = InterruptSource.None;

                e.RomBank[0x3ffe] = 0x00;
                e.RomBank[0x3fff] = 0x09;
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x9F27, VSYNC + LINE + AFLOW)
            .Is(Registers.A, 0xab)
            .CanChange(MemoryAreas.Ram, 0x01fb, 0x01fd) // the flags and PC, from wherever it was
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual(true, emulator.Vera.Interrupt_Vsync_Hit);
        Assert.AreEqual(true, emulator.Vera.Interrupt_Line_Hit);
        Assert.AreEqual(false, emulator.Vera.Interrupt_SpCol_Hit);
        Assert.IsFalse(emulator.Interrupt);
    }

    [TestMethod]
    public async Task Hit_OnlyOnce_Clear()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stz $03
                lda #01
                sta IEN
                ldy #$ff
        .y_loop:
                ldx #$ff
        .x_loop:
                dex
                bne x_loop
                dey
                bne y_loop                

                stp
                .org $900
                inc $03
                lda #01
                sta ISR
                stz IEN
                rti")
            .Setup(e =>
            {
                e.InterruptHit = InterruptSource.None;
                e.InterruptMask = InterruptSource.None;

                e.RomBank[0x3ffe] = 0x00;
                e.RomBank[0x3fff] = 0x09;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x01, emulator.Memory[0x03]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F26]);
        // the next vertical blank sets VSYNC again with IEN off, just without an interrupt (top.v)
        Assert.AreEqual(VSYNC + LINE + AFLOW, emulator.Memory[0x9F27]);
        Assert.IsFalse(emulator.Interrupt);
    }

    [TestMethod]
    public async Task Hit_Many()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stz $03
                lda #01
                sta IEN
                ldy #$ff
        .y_loop:
                ldx #$ff
        .x_loop:
                dex
                bne x_loop
                dey
                bne y_loop                

                stp
                .org $900
                lda #01
                sta ISR
                inc $03 
                rti")
            .Setup(e =>
            {
                e.InterruptHit = InterruptSource.None;
                e.InterruptMask = InterruptSource.None;

                e.RomBank[0x3ffe] = 0x00;
                e.RomBank[0x3fff] = 0x09;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        Assert.AreEqual(0x02, emulator.Memory[0x03]);
    }
}