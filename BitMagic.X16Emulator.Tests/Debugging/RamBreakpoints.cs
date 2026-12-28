using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Debugging;

[TestClass]
public class RamBreakpoints
{
    [TestMethod]
    public async Task NormalRam()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                nop
                nop ; breakpoint
                nop 
                stp")
            .Setup(e => e.Breakpoints[0x811] = 1)
            .Expect(Emulator.EmulatorResult.Breakpoint)
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(Pc: 0x811);
    }

    [TestMethod]
    public async Task BankedRam()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #1
                sta RAM_BANK
                
                lda #$ea ; nop
                sta $a810
                sta $a811
                sta $a812
                lda #$db
                sta $a813

                jmp $a810
                stp")
            .Setup(e =>
            {
                e.Breakpoints[0x10000 + 0x2000 + 0x811] = 1; // 0x811 in ram bank 1
            })
            .Expect(Emulator.EmulatorResult.Breakpoint)
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(Pc: 0xa811);
    }

    [TestMethod]
    public async Task BankedRam2()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #2
                sta RAM_BANK
                
                lda #$ea ; nop
                sta $a810
                sta $a811
                sta $a812
                lda #$db
                sta $a813

                jmp $a810
                stp")
            .Setup(e =>
            {
                e.Breakpoints[0x10000 + (0x2000 * 2) + 0x811] = 1; // 0x811 in ram bank 2
            })
            .Expect(Emulator.EmulatorResult.Breakpoint)
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(Pc: 0xa811);
    }

    [TestMethod]
    public async Task BankedRom()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #1
                sta ROM_BANK
                
                jmp $c810
                stp")
            .Setup(e =>
            {
                e.Breakpoints[0x210000 + 0x4000 + 0x811] = 1; // 0x811 in rom bank 1
                e.RomBank[0x4000 + 0x810] = 0xea; // nops
                e.RomBank[0x4000 + 0x811] = 0xea;
                e.RomBank[0x4000 + 0x812] = 0xea;
                e.RomBank[0x4000 + 0x813] = 0xdb; // stp
            })
            .Expect(Emulator.EmulatorResult.Breakpoint)
            .Run();
        var emulator = run.Emulator;

        emulator.AssertState(Pc: 0xc811);
    }
}
