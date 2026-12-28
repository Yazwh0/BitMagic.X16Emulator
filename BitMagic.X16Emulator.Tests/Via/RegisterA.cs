using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Via;

[TestClass]
public class Register_A
{
    [TestMethod]
    public async Task RegisterA_Defaults()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp").Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x00, emulator.Via.Register_A_OutValue);
        Assert.AreEqual(0xff, emulator.Via.Register_A_InValue);
    }


    [TestMethod]
    public async Task RegisterA()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stp")
            .Setup(e =>
            {
                e.Via.Register_A_OutValue = 0xab;
                e.Via.Register_A_InValue = 0x89;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0xab, emulator.Memory[0x9f01]);
        Assert.AreEqual(0xab, emulator.Memory[0x9f0f]);
        Assert.AreEqual(0xab, emulator.Via.Register_A_OutValue);
        Assert.AreEqual(0x89, emulator.Via.Register_A_InValue);
    }

    [TestMethod]
    public async Task DataDirectionRegister_Set_NothingOut()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta V_DDRA
                stp")
            .Setup(e =>
            {
                e.Via.Register_A_OutValue = 0x00;
                e.Via.Register_A_InValue = 0xff;
                e.Memory[0x9f03] = 0x00;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0xff, emulator.Memory[0x9f03]);
        Assert.AreEqual(0x00, emulator.Memory[0x9f01]);
        Assert.AreEqual(0x00, emulator.Memory[0x9f0f]);
    }

    [TestMethod]
    public async Task DataDirectionRegister_Set_DataOut()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta V_DDRA
                stp")
            .Setup(e =>
            {
                e.Via.Register_A_OutValue = 0xaa;
                e.Via.Register_A_InValue = 0xff;
                e.Memory[0x9f03] = 0x00;
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0xff, emulator.Memory[0x9f03]);
        Assert.AreEqual(0xaa, emulator.Memory[0x9f01]);
        Assert.AreEqual(0xaa, emulator.Memory[0x9f0f]);
    }


    [TestMethod]
    public async Task DataDirectionRegister_SetPartial_DataOut_InNonFF()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta V_DDRA
                stp")
            .Setup(e =>
            {
                e.Via.Register_A_OutValue = 0xaa;
                e.Via.Register_A_InValue = 0x55;
                e.Memory[0x9f03] = 0x00;
                e.A = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x0f, emulator.Memory[0x9f03]);
        Assert.AreEqual(0x0a, emulator.Memory[0x9f01]);
        Assert.AreEqual(0x0a, emulator.Memory[0x9f0f]);
    }

    [TestMethod]
    public async Task DataDirectionRegister_Set_DataOut_Partial()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta V_DDRA
                stp")
            .Setup(e =>
            {
                e.Via.Register_A_OutValue = 0xaa;
                e.Via.Register_A_InValue = 0xff;
                e.Memory[0x9f03] = 0x00;
                e.A = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x0f, emulator.Memory[0x9f03]);
        Assert.AreEqual(0x0a, emulator.Memory[0x9f01]);
        Assert.AreEqual(0x0a, emulator.Memory[0x9f0f]);
    }

    // This is a bit difficult now the joypads are connected
    //[TestMethod]
    //public async Task DataDirectionRegister_Clear()
    //{
    //    var emulator = new Emulator();
    //    emulator.Via.Register_A_OutValue = 0x00;
    //    emulator.Via.Register_A_InValue = 0xff;
    //    emulator.Memory[0x9f03] = 0xff;

    //    await X16TestHelper.Emulate(@"
    //            .machine CommanderX16R40
    //            .org $810
    //            stz V_DDRA
    //            stp",
    //            emulator);

    //    Assert.AreEqual(0x00, emulator.Memory[0x9f03]);
    //    Assert.AreEqual(0xff, emulator.Memory[0x9f01]);
    //    Assert.AreEqual(0xff, emulator.Memory[0x9f0f]);
    //}

    [TestMethod]
    public async Task RegisterA_Set()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                sta V_PRA
                stp")
            .Setup(e =>
            {
                e.Via.Register_A_OutValue = 0x00;
                e.Via.Register_A_InValue = 0xff;
                e.Memory[0x9f03] = 0xff; // all output
                e.A = 0xff;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0xff, emulator.Memory[0x9f01]);
        Assert.AreEqual(0xff, emulator.Memory[0x9f0f]); // ORA should mirror DRA
        Assert.AreEqual(0xff, emulator.Via.Register_A_OutValue);
    }

    [TestMethod]
    public async Task RegisterA_Clear()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stz V_PRA
                stp")
            .Setup(e =>
            {
                e.Via.Register_A_OutValue = 0xff;
                e.Via.Register_A_InValue = 0xff;
                e.Memory[0x9f03] = 0xff; // all output
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x00, emulator.Memory[0x9f01]);
        Assert.AreEqual(0x00, emulator.Memory[0x9f0f]);
        Assert.AreEqual(0x00, emulator.Via.Register_A_OutValue);
    }

    //[TestMethod]
    //public async Task RegisterA_Set_PartialOutput_NothingIn()
    //{
    //    var emulator = new Emulator();
    //    emulator.Via.Register_A_OutValue = 0x00;
    //    emulator.Via.Register_A_InValue = 0x00;
    //    emulator.Memory[0x9f03] = 0x0f; // half output, 1s here should be 1 in the output
    //    emulator.A = 0xff;

    //    await X16TestHelper.Emulate(@"
    //            .machine CommanderX16R40
    //            .org $810
    //            sta V_PRA
    //            stp",
    //            emulator);

    //    Assert.AreEqual(0x0f, emulator.Memory[0x9f01]);
    //    Assert.AreEqual(0x0f, emulator.Memory[0x9f0f]); // ORA should mirror DRA
    //    Assert.AreEqual(0xff, emulator.Via.Register_A_OutValue);
    //    Assert.AreEqual(0x00, emulator.Via.Register_A_InValue);
    //}

    [TestMethod]
    public async Task RegisterA_Clear_PartialOutput_NothingIn()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stz V_PRA
                stp")
            .Setup(e =>
            {
                e.Via.Register_A_OutValue = 0xff;
                e.Via.Register_A_InValue = 0x00;
                e.Memory[0x9f03] = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x00, emulator.Memory[0x9f01]);
        Assert.AreEqual(0x00, emulator.Memory[0x9f0f]); // ORA should mirror DRA
        Assert.AreEqual(0x00, emulator.Via.Register_A_OutValue);
        Assert.AreEqual(0x00, emulator.Via.Register_A_InValue);
    }

    //[TestMethod]
    //public async Task RegisterA_Set_PartialOutput_DataIn()
    //{
    //    var emulator = new Emulator();
    //    emulator.Via.Register_A_OutValue = 0x00;
    //    emulator.Via.Register_A_InValue = 0xaa;
    //    emulator.Memory[0x9f03] = 0x0f; // half output, 1s here should be 1 in the output
    //    emulator.A = 0xff;

    //    await X16TestHelper.Emulate(@"
    //            .machine CommanderX16R40
    //            .org $810
    //            sta V_PRA
    //            stp",
    //            emulator);

    //    Assert.AreEqual(0xaf, emulator.Memory[0x9f01]);
    //    Assert.AreEqual(0xaf, emulator.Memory[0x9f0f]); // ORA should mirror DRA
    //    Assert.AreEqual(0xff, emulator.Via.Register_A_OutValue);
    //    Assert.AreEqual(0xaa, emulator.Via.Register_A_InValue);
    //}

    //[TestMethod]
    //public async Task RegisterA_SetPartial_PartialOutput_DataIn()
    //{
    //    var emulator = new Emulator();
    //    emulator.Via.Register_A_OutValue = 0x00;
    //    emulator.Via.Register_A_InValue = 0xaa;
    //    emulator.Memory[0x9f03] = 0x0f; // half output, 1s here should be 1 in the output
    //    emulator.A = 0x0f;

    //    await X16TestHelper.Emulate(@"
    //            .machine CommanderX16R40
    //            .org $810
    //            sta V_PRA
    //            stp",
    //            emulator);

    //    Assert.AreEqual(0xaf, emulator.Memory[0x9f01]);
    //    Assert.AreEqual(0xaf, emulator.Memory[0x9f0f]); // ORA should mirror DRA
    //    Assert.AreEqual(0x0f, emulator.Via.Register_A_OutValue);
    //    Assert.AreEqual(0xaa, emulator.Via.Register_A_InValue);
    //}

    [TestMethod]
    public async Task RegisterA_Clear_PartialOutput_DataIn()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stz V_PRA
                stp")
            .Setup(e =>
            {
                e.Via.Register_A_OutValue = 0xff;
                e.Via.Register_A_InValue = 0xaa;
                e.Memory[0x9f03] = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0xa0, emulator.Memory[0x9f01]);
        Assert.AreEqual(0xa0, emulator.Memory[0x9f0f]); // ORA should mirror DRA
        Assert.AreEqual(0x00, emulator.Via.Register_A_OutValue);
        Assert.AreEqual(0xaa, emulator.Via.Register_A_InValue);
    }

    [TestMethod]
    public async Task RegisterA_RW_Set()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                trb V_PRA
                stp")
            .Setup(e =>
            {
                e.Via.Register_A_OutValue = 0xff;
                e.Via.Register_A_InValue = 0x00;
                e.Memory[0x9f03] = 0xff; // all output
                e.A = 0x01;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0xfe, emulator.Memory[0x9f01]);
        Assert.AreEqual(0xfe, emulator.Memory[0x9f0f]); // ORA should mirror DRA
        Assert.AreEqual(0xfe, emulator.Via.Register_A_OutValue);
    }
}