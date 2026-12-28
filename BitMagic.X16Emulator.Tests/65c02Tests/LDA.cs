using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class LDA
{
    [TestMethod]
    public async Task Immediate()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                lda #$44
                stp").Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xa9, emulator.Memory[0x810]);
        Assert.AreEqual(0x44, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x44, 0x00, 0x00, 0x813, 2);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Immediate_Flags()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                lda #$44
                stp")
            .Setup(e =>
            {
                e.Carry = true;
                e.Decimal = true;
                e.InterruptDisable = true;
                e.Overflow = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertFlags(false, false, true, true, true, true);
    }

    [TestMethod]
    public async Task Immediate_ZeroFlag()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                lda #$0
                stp").Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xa9, emulator.Memory[0x810]);
        Assert.AreEqual(0x00, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x813, 2);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Immediate_NegativeFlag()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                lda #$ff
                stp").Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xa9, emulator.Memory[0x810]);
        Assert.AreEqual(0xff, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0xff, 0x00, 0x00, 0x813, 2);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task ZeroPage()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                lda $10
                stp")
            .Setup(e => e.Memory[0x10] = 0x44)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xa5, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x44, 0x00, 0x00, 0x813, 3);
        emulator.AssertFlags(false, false, false, false);
    }


    [TestMethod]
    public async Task ZeroPage_FromRom()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                jmp $c000")
            .Setup(e =>
            {
                e.Memory[0x10] = 0x44;

                e.RomBank[0x0000] = 0xa5;
                e.RomBank[0x0001] = 0x10;
                e.RomBank[0x0002] = 0xdb;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x44, 0x00, 0x00, 0xc003);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task ZeroPage_FlagPreserve()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                lda $10
                stp")
            .Setup(e =>
            {
                e.Memory[0x10] = 0x44;
                e.Carry = true;
                e.Decimal = true;
                e.InterruptDisable = true;
                e.Overflow = true;
            })
            .Run();
        var emulator = run.Emulator;

        emulator.AssertFlags(false, false, true, true, true, true);
    }

    [TestMethod]
    public async Task ZeroPageX()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                lda $10, X
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0x44;
                e.X = 2;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xb5, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x44, 0x02, 0x00, 0x813, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task ZeroPageX_Wrap()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                lda $a0, X
                stp")
            .Setup(e =>
            {
                e.Memory[0x12] = 0x44;
                e.X = 0x72;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xb5, emulator.Memory[0x810]);
        Assert.AreEqual(0xa0, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x44, 0x72, 0x00, 0x813, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Absolute()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                lda $400
                stp")
            .Setup(e => e.Memory[0x400] = 0x44)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xad, emulator.Memory[0x810]);
        Assert.AreEqual(0x00, emulator.Memory[0x811]);
        Assert.AreEqual(0x04, emulator.Memory[0x812]);

        // emulation
        emulator.AssertState(0x44, 0x00, 0x00, 0x814, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Absolute_Rom()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                lda $c000
                stp")
            .Setup(e => e.RomBank[0x0] = 0x44)
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x44, 0x00, 0x00, 0x814, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Absolute_BankedRam()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                lda $a000
                stp")
            .Setup(e => e.RamBank[0x0] = 0x44)
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x44, 0x00, 0x00, 0x814, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task AbsoluteX()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                lda $400, X
                stp")
            .Setup(e =>
            {
                e.Memory[0x402] = 0x44;
                e.X = 2;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xbd, emulator.Memory[0x810]);
        Assert.AreEqual(0x00, emulator.Memory[0x811]);
        Assert.AreEqual(0x04, emulator.Memory[0x812]);

        // emulation
        emulator.AssertState(0x44, 0x02, 0x00, 0x814, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task AbsoluteX_FromRom()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                jmp $c000
                ")
            .Setup(e =>
            {
                e.Memory[0x402] = 0x44;
                e.X = 2;

                e.RomBank[0x0000] = 0xbd;
                e.RomBank[0x0001] = 0x00;
                e.RomBank[0x0002] = 0x04;
                e.RomBank[0x0003] = 0xdb;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x44, 0x02, 0x00, 0xc004);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task AbsoluteX_PageBoundry()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                lda $4a0, X
                stp")
            .Setup(e =>
            {
                e.Memory[0x590] = 0x44;
                e.X = 0xf0;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xbd, emulator.Memory[0x810]);
        Assert.AreEqual(0xa0, emulator.Memory[0x811]);
        Assert.AreEqual(0x04, emulator.Memory[0x812]);

        // emulation
        emulator.AssertState(0x44, 0xf0, 0x00, 0x814, 5);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task AbsoluteY()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                lda $400, Y
                stp")
            .Setup(e =>
            {
                e.Memory[0x402] = 0x44;
                e.Y = 2;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xb9, emulator.Memory[0x810]);
        Assert.AreEqual(0x00, emulator.Memory[0x811]);
        Assert.AreEqual(0x04, emulator.Memory[0x812]);

        // emulation
        emulator.AssertState(0x44, 0x00, 0x02, 0x814, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task AbsoluteY_PageBoundry()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                lda $4a0, Y
                stp")
            .Setup(e =>
            {
                e.Memory[0x590] = 0x44;
                e.Y = 0xf0;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xb9, emulator.Memory[0x810]);
        Assert.AreEqual(0xa0, emulator.Memory[0x811]);
        Assert.AreEqual(0x04, emulator.Memory[0x812]);

        // emulation
        emulator.AssertState(0x44, 0x00, 0xf0, 0x814, 5);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task IndirectX()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                lda ($10, X)
                stp")
            .Setup(e =>
            {
                e.Memory[0x402] = 0x44;
                e.Memory[0x12] = 0x02;
                e.Memory[0x13] = 0x04;
                e.X = 2;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xa1, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x44, 0x02, 0x00, 0x813, 6);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task IndirectY()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                lda ($10), Y
                stp")
            .Setup(e =>
            {
                e.Memory[0x402] = 0x44;
                e.Memory[0x10] = 0x01;
                e.Memory[0x11] = 0x04;
                e.Y = 1;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xb1, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x44, 0x00, 0x01, 0x813, 5);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task IndirectY_Zero()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                lda ($10), Y
                stp")
            .Setup(e =>
            {
                e.Memory[0x402] = 0x00;
                e.Memory[0x10] = 0x01;
                e.Memory[0x11] = 0x04;
                e.Y = 1;
                e.Zero = false;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x00, 0x00, 0x01, 0x813, 5);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task IndirectY_FromRom()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                jmp $c000
                ")
            .Setup(e =>
            {
                e.Memory[0x402] = 0x44;
                e.Memory[0x10] = 0x01;
                e.Memory[0x11] = 0x04;
                e.Y = 1;

                e.RomBank[0x0000] = 0xb1;
                e.RomBank[0x0001] = 0x10;
                e.RomBank[0x0002] = 0xdb;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x44, 0x00, 0x01, 0xc003);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task IndirectY_FromBRam()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                jmp $a000
                ")
            .Setup(e =>
            {
                e.Memory[0x402] = 0x44;
                e.Memory[0x10] = 0x01;
                e.Memory[0x11] = 0x04;
                e.Y = 1;

                e.RamBank[0x0000] = 0xb1;
                e.RamBank[0x0001] = 0x10;
                e.RamBank[0x0002] = 0xdb;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x44, 0x00, 0x01, 0xa003);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task IndirectY_PageBoundary()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                lda ($a0), Y
                stp")
            .Setup(e =>
            {
                e.Memory[0x4a0 + 0xf0] = 0x44;
                e.Memory[0xa0] = 0xa0;
                e.Memory[0xa1] = 0x04;
                e.Y = 0xf0;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xb1, emulator.Memory[0x810]);
        Assert.AreEqual(0xa0, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x44, 0x00, 0xf0, 0x813, 6);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task IndirectZp()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                lda ($10)
                stp")
            .Setup(e =>
            {
                e.Memory[0x402] = 0x44;
                e.Memory[0x10] = 0x02;
                e.Memory[0x11] = 0x04;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0xb2, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x44, 0x00, 0x00, 0x813, 5);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task IndirectX_WrapAddress()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                lda ($ff, X)
                stp")
            .Setup(e =>
            {
                // test addresses
                e.Memory[0x0ff] = 0x12;
                e.Memory[0x100] = 0x34;
                e.Memory[0x000] = 0x01;

                e.Memory[0x3412] = 0x02; // wrong
                e.Memory[0x0112] = 0x01; // correct

                e.X = 0;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.A, 0x01)
            .AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task Indirect_WrapAddress()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                lda ($ff)
                stp")
            .Setup(e =>
            {
                // test addresses
                e.Memory[0x0ff] = 0x12;
                e.Memory[0x100] = 0x34;
                e.Memory[0x000] = 0x01;

                e.Memory[0x3412] = 0x02; // wrong
                e.Memory[0x0112] = 0x01; // correct

                e.X = 0;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.A, 0x01)
            .AssertNoOtherChanges();
    }

    [TestMethod]
    public async Task IndirectY_WrapAddress()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp
                lda ($ff), y
                stp")
            .Setup(e =>
            {
                // test addresses
                e.Memory[0x0ff] = 0x12;
                e.Memory[0x100] = 0x34;
                e.Memory[0x000] = 0x01;

                e.Memory[0x3412] = 0x02; // wrong
                e.Memory[0x0112] = 0x01; // correct

                e.Y = 0;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        var snapshot = emulator.Snapshot();

        emulator.EmulateWithTimeout();

        snapshot.Compare().IgnoreVia()
            .Is(Registers.A, 0x01)
            .AssertNoOtherChanges();
    }
}