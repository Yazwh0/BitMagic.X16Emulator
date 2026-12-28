using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class ORA
{
    [TestMethod]
    public async Task Imm()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora #$03
                stp")
            .Setup(e => e.A = 0x2)
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x09, emulator.Memory[0x810]);
        Assert.AreEqual(0x03, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x03, 0x00, 0x00, 0x813, 2);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Imm_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora #$00
                stp")
            .Setup(e => e.A = 0x00)
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x813, 2);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Imm_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora #0b10000000
                stp")
            .Setup(e => e.A = 0b00000001)
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0b10000001, 0x00, 0x00, 0x813, 2);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task Imm_CarryPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora #0b10000001
                stp")
            .Setup(e =>
            {
                e.A = 0b10000000;
                e.Carry = true;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0b10000001, 0x00, 0x00, 0x813, 2);
        emulator.AssertFlags(false, true, false, true);
    }

    [TestMethod]
    public async Task Abs()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x2;
                e.Memory[0x1234] = 0x03;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x0d, emulator.Memory[0x810]);
        Assert.AreEqual(0x34, emulator.Memory[0x811]);
        Assert.AreEqual(0x12, emulator.Memory[0x812]);

        // emulation
        emulator.AssertState(0x03, 0x00, 0x00, 0x814, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Abs_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $1234
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.Memory[0x1234] = 0x00;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x814, 4);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Abs_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $1234
                stp")
            .Setup(e =>
            {
                e.A = 0b10000000;
                e.Memory[0x1234] = 0b00000001;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0b10000001, 0x00, 0x00, 0x814, 4);
        emulator.AssertFlags(false, true, false, false);
    }


    [TestMethod]
    public async Task Abs_CarryPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $1234
                stp")
            .Setup(e =>
            {
                e.A = 0b10000000;
                e.Carry = true;
                e.Memory[0x1234] = 0b00000000;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0b10000000, 0x00, 0x00, 0x814, 4);
        emulator.AssertFlags(false, true, false, true);
    }

    [TestMethod]
    public async Task AbsX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $1200,x
                stp")
            .Setup(e =>
            {
                e.A = 0x2;
                e.Memory[0x1234] = 0x03;
                e.X = 0x34;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x1d, emulator.Memory[0x810]);
        Assert.AreEqual(0x00, emulator.Memory[0x811]);
        Assert.AreEqual(0x12, emulator.Memory[0x812]);

        // emulation
        emulator.AssertState(0x03, 0x34, 0x00, 0x814, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task AbsX_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $1200,x
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.Memory[0x1234] = 0x00;
                e.X = 0x34;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x00, 0x34, 0x00, 0x814, 4);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task AbsX_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $1200,x
                stp")
            .Setup(e =>
            {
                e.A = 0b10000000;
                e.Memory[0x1234] = 0b00000001;
                e.X = 0x34;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0b10000001, 0x34, 0x00, 0x814, 4);
        emulator.AssertFlags(false, true, false, false);
    }


    [TestMethod]
    public async Task AbsX_CarryPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $1200,x
                stp")
            .Setup(e =>
            {
                e.A = 0b10000001;
                e.Carry = true;
                e.Memory[0x1234] = 0b00000001;
                e.X = 0x34;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0b10000001, 0x34, 0x00, 0x814, 4);
        emulator.AssertFlags(false, true, false, true);
    }

    [TestMethod]
    public async Task AbsX_PagePenatly()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $12a0,x
                stp")
            .Setup(e =>
            {
                e.A = 0x2;
                e.Memory[0x1310] = 0x03;
                e.X = 0x70;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x03, 0x70, 0x00, 0x814, 5);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task AbsY()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $1200,y
                stp")
            .Setup(e =>
            {
                e.A = 0x2;
                e.Memory[0x1234] = 0x03;
                e.Y = 0x34;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x19, emulator.Memory[0x810]);
        Assert.AreEqual(0x00, emulator.Memory[0x811]);
        Assert.AreEqual(0x12, emulator.Memory[0x812]);

        // emulation
        emulator.AssertState(0x03, 0x00, 0x34, 0x814, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task AbsY_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $1200,y
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.Memory[0x1234] = 0x00;
                e.Y = 0x34;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x00, 0x00, 0x34, 0x814, 4);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task AbsY_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $1200,y
                stp")
            .Setup(e =>
            {
                e.A = 0b10000010;
                e.Memory[0x1234] = 0b00000010;
                e.Y = 0x34;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0b10000010, 0x00, 0x34, 0x814, 4);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task AbsY_CarryPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $1200,y
                stp")
            .Setup(e =>
            {
                e.A = 0b10000001;
                e.Carry = true;
                e.Memory[0x1234] = 0b00000001;
                e.Y = 0x34;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0b10000001, 0x00, 0x34, 0x814, 4);
        emulator.AssertFlags(false, true, false, true);
    }

    [TestMethod]
    public async Task AbsY_PagePenatly()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $12a0,y
                stp")
            .Setup(e =>
            {
                e.A = 0x2;
                e.Memory[0x1310] = 0x03;
                e.Y = 0x70;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x03, 0x00, 0x70, 0x814, 5);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Zp()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $12
                stp")
            .Setup(e =>
            {
                e.A = 0x2;
                e.Memory[0x12] = 0x03;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x05, emulator.Memory[0x810]);
        Assert.AreEqual(0x12, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x03, 0x00, 0x00, 0x813, 3);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task Zp_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $12
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.Memory[0x12] = 0x00;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x813, 3);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Zp_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $12
                stp")
            .Setup(e =>
            {
                e.A = 0b10000001;
                e.Memory[0x12] = 0b00000001;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0b10000001, 0x00, 0x00, 0x813, 3);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task Zp_CarryPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $12
                stp")
            .Setup(e =>
            {
                e.A = 0b10000001;
                e.Carry = true;
                e.Memory[0x12] = 0b00000001;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0b10000001, 0x00, 0x00, 0x813, 3);
        emulator.AssertFlags(false, true, false, true);
    }

    [TestMethod]
    public async Task ZpX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $10,x
                stp")
            .Setup(e =>
            {
                e.A = 0x2;
                e.Memory[0x12] = 0x03;
                e.X = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x15, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x03, 0x02, 0x00, 0x813, 4);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task ZpX_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $10,x
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.Memory[0x12] = 0x00;
                e.X = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x00, 0x02, 0x00, 0x813, 4);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task ZpX_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $10,x
                stp")
            .Setup(e =>
            {
                e.A = 0b10000001;
                e.Memory[0x12] = 0b00000001;
                e.X = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0b10000001, 0x02, 0x00, 0x813, 4);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task ZpX_CarryPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora $10,x
                stp")
            .Setup(e =>
            {
                e.A = 0b10000001;
                e.Carry = true;
                e.Memory[0x12] = 0b00000001;
                e.X = 0x02;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0b10000001, 0x02, 0x00, 0x813, 4);
        emulator.AssertFlags(false, true, false, true);
    }

    [TestMethod]
    public async Task IndZp()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($12)
                stp")
            .Setup(e =>
            {
                e.A = 0x2;
                e.Memory[0x1234] = 0x03;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x12, emulator.Memory[0x810]);
        Assert.AreEqual(0x12, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x03, 0x00, 0x00, 0x813, 5);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task IndZp_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($12)
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.Memory[0x1234] = 0x00;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x813, 5);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task IndZp_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($12)
                stp")
            .Setup(e =>
            {
                e.A = 0b10000001;
                e.Memory[0x1234] = 0b00000001;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0b10000001, 0x00, 0x00, 0x813, 5);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task IndZp_CarryPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($12)
                stp")
            .Setup(e =>
            {
                e.A = 0b10000001;
                e.Carry = true;
                e.Memory[0x1234] = 0b00000001;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0b10000001, 0x00, 0x00, 0x813, 5);
        emulator.AssertFlags(false, true, false, true);
    }

    [TestMethod]
    public async Task IndX()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($10,x)
                stp")
            .Setup(e =>
            {
                e.A = 0x2;
                e.Memory[0x1234] = 0x03;
                e.X = 0x02;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x01, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x03, 0x02, 0x00, 0x813, 6);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task IndX_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($10,x)
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.Memory[0x1234] = 0x00;
                e.X = 0x02;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x00, 0x02, 0x00, 0x813, 6);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task IndX_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($10,x)
                stp")
            .Setup(e =>
            {
                e.A = 0b10000001;
                e.Memory[0x1234] = 0b00000001;
                e.X = 0x02;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0b10000001, 0x02, 0x00, 0x813, 6);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task IndX_CarryPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($10,x)
                stp")
            .Setup(e =>
            {
                e.A = 0b10000001;
                e.Carry = true;
                e.Memory[0x1234] = 0b00000001;
                e.X = 0x02;
                e.Memory[0x12] = 0x34;
                e.Memory[0x13] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0b10000001, 0x02, 0x00, 0x813, 6);
        emulator.AssertFlags(false, true, false, true);
    }

    [TestMethod]
    public async Task IndY()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($10),y
                stp")
            .Setup(e =>
            {
                e.A = 0x2;
                e.Memory[0x1234] = 0x03;
                e.Y = 0x34;
                e.Memory[0x10] = 0x00;
                e.Memory[0x11] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x11, emulator.Memory[0x810]);
        Assert.AreEqual(0x10, emulator.Memory[0x811]);

        // emulation
        emulator.AssertState(0x03, 0x00, 0x34, 0x813, 5);
        emulator.AssertFlags(false, false, false, false);
    }

    [TestMethod]
    public async Task IndY_Zero()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($10),y
                stp")
            .Setup(e =>
            {
                e.A = 0x00;
                e.Memory[0x1234] = 0x00;
                e.Y = 0x34;
                e.Memory[0x10] = 0x00;
                e.Memory[0x11] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x00, 0x00, 0x34, 0x813, 5);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task IndY_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($10),y
                stp")
            .Setup(e =>
            {
                e.A = 0b10000001;
                e.Memory[0x1234] = 0b00000001;
                e.Y = 0x34;
                e.Memory[0x10] = 0x00;
                e.Memory[0x11] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0b10000001, 0x00, 0x34, 0x813, 5);
        emulator.AssertFlags(false, true, false, false);
    }

    [TestMethod]
    public async Task IndY_CarryPreserve()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($10),y
                stp")
            .Setup(e =>
            {
                e.A = 0b10000001;
                e.Carry = true;
                e.Memory[0x1234] = 0b00000001;
                e.Y = 0x34;
                e.Memory[0x10] = 0x00;
                e.Memory[0x11] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0b10000001, 0x00, 0x34, 0x813, 5);
        emulator.AssertFlags(false, true, false, true);
    }

    [TestMethod]
    public async Task IndY_PagePenatly()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                ora ($10),y
                stp")
            .Setup(e =>
            {
                e.A = 0x2;
                e.Memory[0x1310] = 0x03;
                e.Y = 0x70;
                e.Memory[0x10] = 0xa0;
                e.Memory[0x11] = 0x12;
            })
            .Run();
        var emulator = run.Emulator;

        // emulation
        emulator.AssertState(0x03, 0x00, 0x70, 0x813, 6);
        emulator.AssertFlags(false, false, false, false);
    }
}