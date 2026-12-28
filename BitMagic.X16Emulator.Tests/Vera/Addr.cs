using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Vera;

[TestClass]
public class Addr
{
    [TestMethod]
    public async Task AddrL_Set_Data0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta ADDRx_L
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 2;
                e.Vera.Data0_Address = 0x0000;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x000ff, emulator.Vera.Data0_Address);
        Assert.AreEqual(0x00000, emulator.Vera.Data1_Address);

        Assert.AreEqual(0xff, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x20, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task AddrL_Set_Data1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta ADDRx_L
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 2;
                e.Vera.Data1_Address = 0x0000;
                e.A = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x00000, emulator.Vera.Data0_Address);
        Assert.AreEqual(0x000ff, emulator.Vera.Data1_Address);

        Assert.AreEqual(0xff, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x20, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task AddrM_Set_Data0()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta ADDRx_M
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 2;
                e.Vera.Data0_Address = 0x0000;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x0ff00, emulator.Vera.Data0_Address);
        Assert.AreEqual(0x00000, emulator.Vera.Data1_Address);

        Assert.AreEqual(0x00, emulator.Memory[0x9F20]);
        Assert.AreEqual(0xff, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x20, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task AddrM_Set_Data1()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta ADDRx_M
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 2;
                e.Vera.Data1_Address = 0x0000;
                e.A = 0xff;
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x00000, emulator.Vera.Data0_Address);
        Assert.AreEqual(0x0ff00, emulator.Vera.Data1_Address);

        Assert.AreEqual(0x00, emulator.Memory[0x9F20]);
        Assert.AreEqual(0xff, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x20, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task AddrH_Set_Data0_HighBit()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta ADDRx_H
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x2345;
                e.A = 0x01; // for 0x1235,
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x12345, emulator.Vera.Data0_Address);
        Assert.AreEqual(0x00000, emulator.Vera.Data1_Address);

        Assert.AreEqual(0x45, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x23, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x01, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task AddrH_Set_Data1_HighBit()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta ADDRx_H
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 0;
                e.Vera.Data1_Address = 0x2345;
                e.A = 0x01; // for 0x1235, 
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x00000, emulator.Vera.Data0_Address);
        Assert.AreEqual(0x12345, emulator.Vera.Data1_Address);

        Assert.AreEqual(0x45, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x23, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x01, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task AddrH_Set_Data0_StepChange()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta ADDRx_H
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x2345;
                e.A = 0x50; // for 0x1235,
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x02345, emulator.Vera.Data0_Address);
        Assert.AreEqual(0x00000, emulator.Vera.Data1_Address);

        Assert.AreEqual(16, emulator.Vera.Data0_Step);
        Assert.AreEqual(0, emulator.Vera.Data1_Step);

        Assert.AreEqual(0x45, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x23, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x50, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task AddrH_Set_Data1_StepChange()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta ADDRx_H
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 0;
                e.Vera.Data1_Address = 0x2345;
                e.A = 0x50; // for 0x1235, 
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x00000, emulator.Vera.Data0_Address);
        Assert.AreEqual(0x02345, emulator.Vera.Data1_Address);

        Assert.AreEqual(0, emulator.Vera.Data0_Step);
        Assert.AreEqual(16, emulator.Vera.Data1_Step);

        Assert.AreEqual(0x45, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x23, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x50, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task AddrH_Set_Data0_StepChange_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta ADDRx_H
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 0;
                e.Vera.Data0_Address = 0x2345;
                e.A = 0x58;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x02345, emulator.Vera.Data0_Address);
        Assert.AreEqual(0x00000, emulator.Vera.Data1_Address);

        Assert.AreEqual(-16, emulator.Vera.Data0_Step);
        Assert.AreEqual(0, emulator.Vera.Data1_Step);

        Assert.AreEqual(0x45, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x23, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x58, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task AddrH_Set_Data1_StepChange_Negative()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta ADDRx_H
                stp")
            .Setup(e =>
            {
                e.Vera.Data1_Step = 0;
                e.Vera.Data1_Address = 0x2345;
                e.A = 0x58; 
                e.Vera.AddrSel = true;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x00000, emulator.Vera.Data0_Address);
        Assert.AreEqual(0x02345, emulator.Vera.Data1_Address);

        Assert.AreEqual(0, emulator.Vera.Data0_Step);
        Assert.AreEqual(-16, emulator.Vera.Data1_Step);

        Assert.AreEqual(0x45, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x23, emulator.Memory[0x9F21]);
        Assert.AreEqual(0x58, emulator.Memory[0x9F22]);
    }

    [TestMethod]
    public async Task AddrH_Set_CorrectMask()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta ADDRx_H
                stp")
            .Setup(e =>
            {
                e.Vera.Data0_Step = 2;
                e.Vera.Data0_Address = 0x0000;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x10000, emulator.Vera.Data0_Address);
        Assert.AreEqual(0x00000, emulator.Vera.Data1_Address);

        Assert.AreEqual(0x00, emulator.Memory[0x9F20]);
        Assert.AreEqual(0x00, emulator.Memory[0x9F21]);
        Assert.AreEqual(0xff, emulator.Memory[0x9F22]); // all bits read back, including the nibble increment and address (top.v)
    }
}