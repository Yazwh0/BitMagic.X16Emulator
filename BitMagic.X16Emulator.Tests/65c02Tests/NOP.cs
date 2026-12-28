using BitMagic.X16Emulator.Snapshot;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BitMagic.X16Emulator.Tests.Opcodes65c02;

[TestClass]
public class NOP
{
    [TestMethod]
    public async Task Nop()
    {
        using var run = await X16Test.Code(@"                
                .machine CommanderX16R40
                .org $810
                nop
                stp").Run();

        run.Compare()
            .Is(MemoryAreas.Ram, 0x810, 0xea)
            .Is(Registers.A, 0x00)
            .Flags()
            .StoppedAt(0x812, cycles: 2)
            .AssertNoOtherChangesExceptIo();
    }
}

