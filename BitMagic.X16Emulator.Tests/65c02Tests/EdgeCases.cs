using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

// 65C02 behaviour from 6502.org's 65C02 opcodes and decimal mode tutorials, that isn't covered by the per opcode tests.
[TestClass]
public class EdgeCases
{
    private static Task<X16TestRun> Run(Emulator emulator, string code) =>
        X16Test.Code($@"
                .machine CommanderX16R40
                .org $810
                {code}
                stp").Run(emulator);

    // Z is from A AND the value before the write, so an earlier Z is cleared
    [TestMethod]
    public async Task Tsb_ClearsZero()
    {
        using var emulator = new Emulator();
        emulator.A = 0x03;
        emulator.Memory[0x10] = 0x01;
        emulator.Zero = true;

        var run = await Run(emulator, "tsb $10");

        run.Compare()
            .Is(MemoryAreas.Ram, 0x10, 0x03)
            .Flags()
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Trb_ClearsZero()
    {
        using var emulator = new Emulator();
        emulator.A = 0x01;
        emulator.Memory[0x1234] = 0x03;
        emulator.Zero = true;

        var run = await Run(emulator, "trb $1234");

        run.Compare()
            .Is(MemoryAreas.Ram, 0x1234, 0x02)
            .Flags()
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Adc_Decimal_Overflow()
    {
        using var emulator = new Emulator();
        emulator.A = 0x79;
        emulator.Carry = true;
        emulator.Decimal = true;

        var run = await Run(emulator, "adc #$00");

        run.Compare()
            .Is(Registers.A, 0x80)
            .Flags(CpuFlags.Negative, CpuFlags.Overflow, CpuFlags.Decimal)
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Sbc_Decimal_Overflow()
    {
        using var emulator = new Emulator();
        emulator.A = 0x80;
        emulator.Carry = true;
        emulator.Decimal = true;

        var run = await Run(emulator, "sbc #$01");

        run.Compare()
            .Is(Registers.A, 0x79)
            .Flags(CpuFlags.Overflow, CpuFlags.Carry, CpuFlags.Decimal)
            .StoppedAt(0x813, cycles: 3)
            .AssertNoOtherChangesExceptIo();
    }

    // not valid bcd, the 65c02 gives a different result to the 6502
    [TestMethod]
    public async Task Sbc_Decimal_InvalidBcd()
    {
        using var emulator = new Emulator();
        emulator.A = 0x00;
        emulator.Decimal = true;

        var run = await Run(emulator, "sbc #$0a");

        run.Compare()
            .Is(Registers.A, 0x8f)
            .Flags(CpuFlags.Negative, CpuFlags.Decimal)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Sbc_Decimal_Zp()
    {
        using var emulator = new Emulator();
        emulator.A = 0x42;
        emulator.Carry = true;
        emulator.Decimal = true;
        emulator.Memory[0x10] = 0x13;

        var run = await Run(emulator, "sbc $10");

        run.Compare()
            .Is(Registers.A, 0x29)
            .Flags(CpuFlags.Carry, CpuFlags.Decimal)
            .StoppedAt(0x813, cycles: 4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task Nmi_ClearsDecimal()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                nop
                stp
                .org $900
                stp")
            .Setup(e =>
            {
                e.Nmi = true;
                e.Decimal = true;

                e.RomBank[0x3ffa] = 0x00;
                e.RomBank[0x3ffb] = 0x09;
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x01fb, [0x28, 0x10, 0x08]) // the flags and PC
            .Is(Registers.Sp, 0x1fa)
            .Flags(CpuFlags.InterruptDisable)
            .InterruptLines(nmi: true)
            .StoppedAt(0x901)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual(0b00101000, emulator.Memory[0x1fb] & 0b00111000, "pushed with D set and B clear");
    }

    // nmi is edge triggered, so holding the line only gives one nmi
    [TestMethod]
    public async Task Nmi_HeldLine_TakenOnce()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ldx #$00
            .loop:
                dex
                bne loop
                stp
                .org $900
                inc $10
                rti")
            .Setup(e =>
            {
                e.Nmi = true;

                e.RomBank[0x3ffa] = 0x00;
                e.RomBank[0x3ffb] = 0x09;
            })
            .Run();
        var emulator = run.Emulator;

        run.Compare()
            .Is(MemoryAreas.Ram, 0x0010, 0x01)
            .Is(MemoryAreas.Ram, 0x01fb, [0x20, 0x10, 0x08]) // the flags and PC
            .Flags(CpuFlags.Zero)
            .StoppedAt(0x816)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual(0x01, emulator.Memory[0x10], "nmi count");
    }

    [TestMethod]
    public async Task Nmi_AlreadyHigh_NotTaken()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                nop
                stp
                .org $900
                inc $10
                rti")
            .Setup(e =>
            {
                e.Nmi = true;
                e.NmiPrevious = true;

                e.RomBank[0x3ffa] = 0x00;
                e.RomBank[0x3ffb] = 0x09;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x00, emulator.Memory[0x10], "nmi count");
    }

    // rom isn't written, but the flags are as if it was
    [TestMethod]
    public async Task Inc_Rom_SetsFlags()
    {
        using var emulator = new Emulator();
        emulator.RomBank[0x0000] = 0xff;

        var run = await Run(emulator, "inc $c000");

        run.Compare()
            .Flags(CpuFlags.Zero)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual(0xff, emulator.RomBank[0x0000]);
    }

    [TestMethod]
    public async Task Dec_Rom_SetsFlags()
    {
        using var emulator = new Emulator();
        emulator.RomBank[0x0000] = 0x00;

        var run = await Run(emulator, "dec $c000");

        run.Compare()
            .Flags(CpuFlags.Negative)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual(0x00, emulator.RomBank[0x0000]);
    }

    [TestMethod]
    public async Task Rol_Rom_CarryIn()
    {
        using var emulator = new Emulator();
        emulator.RomBank[0x0000] = 0x80;
        emulator.Carry = true;

        var run = await Run(emulator, "rol $c000");

        run.Compare()
            .Flags(CpuFlags.Carry)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual(0x80, emulator.RomBank[0x0000]);
    }

    [TestMethod]
    public async Task Ror_Rom_CarryIn()
    {
        using var emulator = new Emulator();
        emulator.RomBank[0x0000] = 0x01;
        emulator.Carry = true;

        var run = await Run(emulator, "ror $c000");

        run.Compare()
            .Flags(CpuFlags.Negative, CpuFlags.Carry)
            .AssertNoOtherChangesExceptIo();

        Assert.AreEqual(0x01, emulator.RomBank[0x0000]);
    }

    // $00 is the ram bank, so changing it any way switches bank
    [TestMethod]
    [DataRow("lda #$01\n sta $00\n asl $00")]
    [DataRow("lda #$04\n sta $00\n lsr $00")]
    [DataRow("lda #$01\n sta $00\n rol $00")]
    [DataRow("lda #$05\n sta $00\n ror $00")]
    [DataRow("lda #$02\n tsb $00")]
    [DataRow("lda #$03\n sta $00\n lda #$01\n trb $00")]
    [DataRow("smb1 $00")]
    [DataRow("lda #$03\n sta $00\n rmb0 $00")]
    public async Task ZpReadModifyWrite_SwitchesRamBank(string code)
    {
        using var emulator = new Emulator();
        emulator.RamBank[0x2000 * 2] = 0xff;

        var run = await Run(emulator, $"{code}\n ldx $a000");

        run.Compare()
            .Is(MemoryAreas.Ram, 0x00, 0x02)
            .Is(Registers.X, 0xff)
            .Is(CpuFlags.Negative, true)
            .CanChange(Registers.A)
            .CanChange(CpuFlags.Carry)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    [DataRow("bit $12ff, x", 5)]
    [DataRow("asl $12ff, x", 7)]
    [DataRow("lsr $12ff, x", 7)]
    [DataRow("rol $12ff, x", 7)]
    [DataRow("ror $12ff, x", 7)]
    [DataRow("inc $12ff, x", 7)]
    [DataRow("inc $1200, x", 7)]
    public async Task AbsX_PageCross_Cycles(string code, int cycles)
    {
        using var emulator = new Emulator();
        emulator.X = 0x01;

        var run = await Run(emulator, code);

        run.Compare()
            .StoppedAt(0x814, cycles: cycles)
            .CanChange(CpuFlags.Zero)
            .CanChange(MemoryAreas.Ram, 0x1201)
            .CanChange(MemoryAreas.Ram, 0x1300)
            .AssertNoOtherChangesExceptIo();
    }

    // a read of $9f28 is the live scanline, which cmp has to see. Retries in case the line changes between the two.
    [TestMethod]
    public async Task Cmp_Scanline()
    {
        using var emulator = new Emulator();

        await Run(emulator, /*lang=bmasm*/ @"
                ldx #$00
            .loop:
                dex
                bne loop
            .retry:
                lda $9f28
                cmp $9f28
                bne retry");

        Assert.AreNotEqual(0x00, emulator.A, "should be past the first scanline");
        Assert.IsTrue(emulator.Zero);
    }
}
