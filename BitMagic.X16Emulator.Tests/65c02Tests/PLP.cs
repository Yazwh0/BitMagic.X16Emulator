using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BitMagic.X16Emulator.Tests;

[TestClass]
public class PLP
{
    [TestMethod]
    public async Task Plp_Carry()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                plp
                stp")
            .Setup(e =>
            {
                e.Memory[0x1ff] = 0x01 + 0x30;
                e.StackPointer = 0x1fe; // one item on the stack
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x28, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 4);
        emulator.AssertFlags(false, false, false, true);
    }

    [TestMethod]
    public async Task Plp_Zero()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                plp
                stp")
            .Setup(e =>
            {
                e.Memory[0x1ff] = 0x02 + 0x30;
                e.StackPointer = 0x1fe; // one item on the stack
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x28, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 4);
        emulator.AssertFlags(true, false, false, false);
    }

    [TestMethod]
    public async Task Plp_Interrupt()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                plp
                stp")
            .Setup(e =>
            {
                e.Memory[0x1ff] = 0x04 + 0x30;
                e.StackPointer = 0x1fe; // one item on the stack
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x28, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 4);
        emulator.AssertFlags(false, false, false, false, true);
    }

    [TestMethod]
    public async Task Plp_Decimal ()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                plp
                stp")
            .Setup(e =>
            {
                e.Memory[0x1ff] = 0x08 + 0x30;
                e.StackPointer = 0x1fe; // one item on the stack
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x28, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 4);
        emulator.AssertFlags(false, false, false, false, false, true);
    }

    [TestMethod]
    public async Task Plp_Overflow()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                plp
                stp")
            .Setup(e =>
            {
                e.Memory[0x1ff] = 0x40 + 0x30;
                e.StackPointer = 0x1fe; // one item on the stack
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x28, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 4);
        emulator.AssertFlags(false, false, true, false, false, false);
    }

    [TestMethod]
    public async Task Plp_Negative()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                plp
                stp")
            .Setup(e =>
            {
                e.Memory[0x1ff] = 0x80 + 0x30;
                e.StackPointer = 0x1fe; // one item on the stack
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x28, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 4);
        emulator.AssertFlags(false, true, false, false, false, false);
    }

    [TestMethod]
    public async Task Plp_All()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                plp
                stp")
            .Setup(e =>
            {
                e.Memory[0x1ff] = 0xff;
                e.StackPointer = 0x1fe; // one item on the stack
            })
            .Run();
        var emulator = run.Emulator;

        // compilation
        Assert.AreEqual(0x28, emulator.Memory[0x810]);

        // emulation
        emulator.AssertState(0x00, 0x00, 0x00, 0x812, 4);
        emulator.AssertFlags(true, true, true, true, true, true);
    }
}