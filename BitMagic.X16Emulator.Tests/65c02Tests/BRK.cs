using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class Brk
{
    [TestMethod]
    public async Task Brk_Causes_Stop()
    {
        using var run = await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                brk
                ")
            .Setup(e =>
            {
                e.Nmi = false;

                e.RomBank[0x3ffa] = 0x00;
                e.RomBank[0x3ffb] = 0x09;
            })
            .Expect(Emulator.EmulatorResult.BrkHit)
            .Run();
    }
}