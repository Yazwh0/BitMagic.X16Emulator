using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Debugging;

[TestClass]
public class RomBreakpoints
{
    [TestMethod]
    public async Task CurrentRom()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $c000")
            .Setup(e =>
            {
                e.Breakpoints[0xc001] = 1;
                e.Breakpoints[0x210000 + (0x4000 * 0) + 0x0001] = 1;

                e.RomBank[0x0000] = 0xea;
                e.RomBank[0x0001] = 0xea;
                e.RomBank[0x0002] = 0xea;
                e.RomBank[0x0003] = 0xdb;
            })
            .Expect(Emulator.EmulatorResult.Breakpoint)
            .Run();

        run.Compare()
            .StoppedAt(0xc001)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task CurrentRomHigh()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $fff0")
            .Setup(e =>
            {
                e.Breakpoints[0xfff1] = 1;
                e.Breakpoints[0x210000 + (0x4000 * 0) + 0x3ff1] = 1;

                e.RomBank[0x3ff0] = 0xea;
                e.RomBank[0x3ff1] = 0xea;
                e.RomBank[0x3ff2] = 0xea;
                e.RomBank[0x3ff3] = 0xdb;
            })
            .Expect(Emulator.EmulatorResult.Breakpoint)
            .Run();

        run.Compare()
            .StoppedAt(0xfff1)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task SwitchRom()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                sta $01
                jmp $c000")
            .Setup(e =>
            {
                e.Breakpoints[0x210000 + (0x4000 * 1) + 0x0001] = 1;

                e.RomBank[0x4000] = 0xea;
                e.RomBank[0x4001] = 0xea;
                e.RomBank[0x4002] = 0xea;
                e.RomBank[0x4003] = 0xdb;
            })
            .Expect(Emulator.EmulatorResult.Breakpoint)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x0001, 0x01)
            .Is(Registers.A, 0x01)
            .StoppedAt(0xc001)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task SwitchRomHigh()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                sta $01
                jmp $fff0")
            .Setup(e =>
            {
                e.Breakpoints[0x210000 + (0x4000 * 1) + 0x3ff1] = 1;

                e.RomBank[0x7ff0] = 0xea;
                e.RomBank[0x7ff1] = 0xea;
                e.RomBank[0x7ff2] = 0xea;
                e.RomBank[0x7ff3] = 0xdb;
            })
            .Expect(Emulator.EmulatorResult.Breakpoint)
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x0001, 0x01)
            .Is(Registers.A, 0x01)
            .StoppedAt(0xfff1)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task SwitchRomBackNotFire()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                sta $01
                stz $01
                jmp $c000")
            .Setup(e =>
            {
                e.Breakpoints[0x210000 + (0x4000 * 1) + 0x0001] = 1;

                e.RomBank[0x0000] = 0xea;
                e.RomBank[0x0001] = 0xea;
                e.RomBank[0x0002] = 0xea;
                e.RomBank[0x0003] = 0xdb;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x01)
            .StoppedAt(0xc004)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task SwitchRomBackNotFireHigh()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                sta $01
                stz $01
                jmp $fff0")
            .Setup(e =>
            {
                e.Breakpoints[0x210000 + (0x4000 * 1) + 0xfff1] = 1;

                e.RomBank[0x3ff0] = 0xea;
                e.RomBank[0x3ff1] = 0xea;
                e.RomBank[0x3ff2] = 0xea;
                e.RomBank[0x3ff3] = 0xdb;
            })
            .Run();

        run.Compare()
            .Is(Registers.A, 0x01)
            .StoppedAt(0xfff4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task SwitchRomNotFire()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                sta $01

                jmp $c000")
            .Setup(e =>
            {
                e.Breakpoints[0xc001] = 1;
                e.Breakpoints[0x210000 + (0x0000 * 0) + 0x0001] = 1;

                e.RomBank[0x0000] = 0xea;
                e.RomBank[0x0001] = 0xea;
                e.RomBank[0x0002] = 0xea;
                e.RomBank[0x0003] = 0xdb;

                e.RomBank[0x4000] = 0xea;
                e.RomBank[0x4001] = 0xea;
                e.RomBank[0x4002] = 0xea;
                e.RomBank[0x4003] = 0xdb;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x0001, 0x01)
            .Is(Registers.A, 0x01)
            .StoppedAt(0xc004)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task SwitchRomNotFireHigh()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                sta $01

                jmp $fff0")
            .Setup(e =>
            {
                e.Breakpoints[0xc001] = 1;
                e.Breakpoints[0x210000 + (0x0000 * 0) + 0x3ff1] = 1;

                e.RomBank[0x3ff0] = 0xea;
                e.RomBank[0x3ff1] = 0xea;
                e.RomBank[0x3ff2] = 0xea;
                e.RomBank[0x3ff3] = 0xdb;

                e.RomBank[0x7ff0] = 0xea;
                e.RomBank[0x7ff1] = 0xea;
                e.RomBank[0x7ff2] = 0xea;
                e.RomBank[0x7ff3] = 0xdb;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x0001, 0x01)
            .Is(Registers.A, 0x01)
            .StoppedAt(0xfff4)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task SwitchRomTwiceNotFire()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                sta $01

                lda #02
                sta $01

                jmp $c000")
            .Setup(e =>
            {
                e.Breakpoints[0x210000 + (0x0000 * 1) + 0x0001] = 1;

                e.RomBank[0x0000] = 0xea;
                e.RomBank[0x0001] = 0xea;
                e.RomBank[0x0002] = 0xea;
                e.RomBank[0x0003] = 0xdb;

                e.RomBank[0x4000] = 0xea;
                e.RomBank[0x4001] = 0xea;
                e.RomBank[0x4002] = 0xea;
                e.RomBank[0x4003] = 0xdb;

                e.RomBank[0x8000] = 0xea;
                e.RomBank[0x8001] = 0xea;
                e.RomBank[0x8002] = 0xea;
                e.RomBank[0x8003] = 0xdb;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x0001, 0x02)
            .Is(Registers.A, 0x02)
            .StoppedAt(0xc004)
            .AssertNoOtherChangesExceptIo();
    }

    [TestMethod]
    public async Task SwitchRomTwiceNotFireHigh()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                lda #01
                sta $01

                lda #02
                sta $01

                jmp $fff0")
            .Setup(e =>
            {
                e.Breakpoints[0x210000 + (0x0000 * 1) + 0x3ff1] = 1;

                e.RomBank[0x3ff0] = 0xea;
                e.RomBank[0x3ff1] = 0xea;
                e.RomBank[0x3ff2] = 0xea;
                e.RomBank[0x3ff3] = 0xdb;

                e.RomBank[0x7ff0] = 0xea;
                e.RomBank[0x7ff1] = 0xea;
                e.RomBank[0x7ff2] = 0xea;
                e.RomBank[0x7ff3] = 0xdb;

                e.RomBank[0xbff0] = 0xea;
                e.RomBank[0xbff1] = 0xea;
                e.RomBank[0xbff2] = 0xea;
                e.RomBank[0xbff3] = 0xdb;
            })
            .Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x0001, 0x02)
            .Is(Registers.A, 0x02)
            .StoppedAt(0xfff4)
            .AssertNoOtherChangesExceptIo();
    }
}
