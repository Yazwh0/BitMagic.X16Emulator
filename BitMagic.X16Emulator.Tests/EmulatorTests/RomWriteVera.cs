using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Core;

[TestClass]
public class RomWriteVera
{
    [TestMethod]
    public async Task Write_L0BaseAddress()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $c000
                ")
            .Setup(e =>
            {
                e.RomBank[0x0000] = 0x8d;
                e.RomBank[0x0001] = 0x2e;
                e.RomBank[0x0002] = 0x9f;
                e.RomBank[0x0003] = 0xdb;

                e.A = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual((uint)0x1e00, emulator.Vera.Layer0_MapAddress);
    }

    [TestMethod]
    public async Task Write_L1BaseAddress()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $c000
                ")
            .Setup(e =>
            {
                e.RomBank[0x0000] = 0x8d;
                e.RomBank[0x0001] = 0x35;
                e.RomBank[0x0002] = 0x9f;
                e.RomBank[0x0003] = 0xdb;

                e.A = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual((uint)0x1e00, emulator.Vera.Layer1_MapAddress);
    }

    [TestMethod]
    public async Task ReadWrite_AddrL()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                jmp $c000
                ")
            .Setup(e =>
            {
                e.RomBank[0x0000] = 0x8d; // sta
                e.RomBank[0x0001] = 0x20;
                e.RomBank[0x0002] = 0x9f;
                e.RomBank[0x0003] = 0xad; // lda 
                e.RomBank[0x0004] = 0x20;
                e.RomBank[0x0005] = 0x9f;
                e.RomBank[0x0006] = 0xdb;

                e.A = 0x0f;
            })
            .Run();
        var emulator = run.Emulator;

        Assert.AreEqual(0x0f, emulator.Vera.Data0_Address);
        Assert.AreEqual(0x0f, emulator.Memory[0x9f20]);
        Assert.AreEqual(0x0f, emulator.A);
    }
}