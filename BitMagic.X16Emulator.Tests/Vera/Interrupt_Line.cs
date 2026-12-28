using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class Interrupt_Line
{
    private const int VSYNC = 0x01;
    private const int LINE = 0x02;
    private const int AFLOW = 0x08;

    [TestMethod]
    public async Task Hit()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #100             ; line 100
                sta IRQLINE_L
                lda #02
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
            .Is(MemoryAreas.Ram, 0x9F27, LINE + AFLOW)
            .Is(Registers.A, 0x02)
            .Is(Registers.Sp, 0x1fa)
            .Flags(CpuFlags.InterruptDisable)
            .StoppedAt(0x901)
            .CanChange(Registers.X)
            .CanChange(Registers.Y)
            .CanChange(MemoryAreas.Ram, 0x01fb, 0x01fd) // the flags and PC, from wherever it was
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual(false, emulator.Vera.Interrupt_Vsync_Hit);
        Assert.AreEqual(true, emulator.Vera.Interrupt_Line_Hit);
        Assert.AreEqual(false, emulator.Vera.Interrupt_SpCol_Hit);
        Assert.IsTrue(emulator.Vera.Beam_X <= 31); // can vary, but should be close to the start
        Assert.AreEqual(100, emulator.Vera.Beam_Y);
    }

    [TestMethod]
    public async Task Hit_Wai()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sei
                lda #100             ; line 100
                sta IRQLINE_L
                lda #02
                sta IEN
                wai            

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
        Assert.AreEqual(true, emulator.Vera.Interrupt_Line_Hit);
        Assert.AreEqual(false, emulator.Vera.Interrupt_SpCol_Hit);
        Assert.AreEqual(LINE + AFLOW, emulator.Memory[0x9F27]);
        Assert.IsTrue(emulator.Vera.Beam_X <= 31); // can vary, but should be close to the start
        Assert.AreEqual(100, emulator.Vera.Beam_Y);
    }

    [TestMethod]
    public async Task Hit_Wai_Twice()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sei
                lda #100             ; line 100
                sta IRQLINE_L
                lda #02
                sta IEN
                wai            
                sta ISR
                wai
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
        // a vertical blank passes between the two line interrupts: VERA sets VSYNC whatever IEN says (top.v)
        Assert.AreEqual(true, emulator.Vera.Interrupt_Vsync_Hit);
        Assert.AreEqual(true, emulator.Vera.Interrupt_Line_Hit);
        Assert.AreEqual(false, emulator.Vera.Interrupt_SpCol_Hit);
        Assert.AreEqual(VSYNC + LINE + AFLOW, emulator.Memory[0x9F27]);
        Assert.IsTrue(emulator.Vera.Beam_X <= 31); // can vary, but should be close to the start
        Assert.AreEqual(100, emulator.Vera.Beam_Y);
    }

    [TestMethod]
    public async Task Hit_Line0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #0             ; line 0
                sta IRQLINE_L
                lda #02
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
            .Is(Registers.A, 0x02)
            .Is(Registers.Sp, 0x1fa)
            .Flags(CpuFlags.InterruptDisable)
            .StoppedAt(0x901)
            .CanChange(Registers.X)
            .CanChange(Registers.Y)
            .CanChange(MemoryAreas.Ram, 0x01fb, 0x01fd) // the flags and PC, from wherever it was
            .AssertNoOtherChangesExceptIo();

        // a vertical blank comes before line 0: VERA sets VSYNC whatever IEN says (top.v)
        Assert.AreEqual(true, emulator.Vera.Interrupt_Vsync_Hit);
        Assert.AreEqual(true, emulator.Vera.Interrupt_Line_Hit);
        Assert.AreEqual(false, emulator.Vera.Interrupt_SpCol_Hit);
        Assert.AreEqual(0, emulator.Vera.Beam_Y);
    }

    [TestMethod]
    public async Task Hit_Reset()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #100             ; line 100
                sta IRQLINE_L
                lda #02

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
                lda #02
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
    }

    [TestMethod]
    public async Task Hit_OnlyOnce()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stz $03
                lda #100             ; line 100
                sta IRQLINE_L
                lda #02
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
                lda #02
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
    }

    [TestMethod]
    public async Task Hit_Many()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stz $03
                lda #100             ; line 100
                sta IRQLINE_L
                lda #02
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
                lda #02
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
        Assert.AreEqual(0x03, emulator.Memory[0x03]);
    }
}