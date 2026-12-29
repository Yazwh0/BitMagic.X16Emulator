using BitMagic.Compiler.Exceptions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class Parsing
{
    [TestMethod]
    public async Task Stz_AbsInd_Error()
    {
        using var emulator = new Emulator();

        var exception = false;
        try
        {
            await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stz ($abcd), x
                stp").Run(emulator);
        } 
        catch (CannotCompileException)
        {
            exception = true;
        }

        Assert.IsTrue(exception, "No exception hit.");
    }

    [TestMethod]
    public async Task Stz_AbsZpInd_Error()
    {
        using var emulator = new Emulator();

        var exception = false;
        try
        {
            await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stz ($ab), x
                stp").Run(emulator);
        }
        catch (CannotCompileException)
        {
            exception = true;
        }

        Assert.IsTrue(exception, "No exception hit.");
    }

    [TestMethod]
    public async Task Stz_Ind_Error()
    {
        using var emulator = new Emulator();

        var exception = false;
        try
        {
            await X16Test.Code(@"
                .machine CommanderX16R40
                .org $810
                stz ($abcd)
                stp").Run(emulator);
        }
        catch (CannotCompileException)
        {
            exception = true;
        }

        Assert.IsTrue(exception, "No exception hit.");
    }
}