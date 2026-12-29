using BitMagic.Common;
using BitMagic.Cpu;
using BitMagic.Decompiler;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Cpu;

// The description of each CPU's instructions (ICpu), which the compiler, disassembler and debugger share
[TestClass]
public class Descriptions
{
    private static ICpu Get(string name) => CpuFactory.GetCpu(name);

    // the debugger finds the description by the emulator's CPU's name
    [TestMethod]
    public void EveryCpuTheEmulatorHas_IsDescribed()
    {
        foreach (var name in EmulatorCpu.Names)
        {
            using var emulator = new Emulator(new EmulatorOptions { Cpu = name });
            Assert.AreEqual(name, emulator.Cpu.Name);
            Assert.AreEqual(name, Get(name).Name);
        }
    }

    // The operand has bytes that aren't its own, as it does in the history
    [TestMethod]
    [DataRow("WDC65c816", 0xa9, 0x00, "#$1234")]        // lda, 16 bit
    [DataRow("WDC65c816", 0xa9, 0x20, "#$34")]
    [DataRow("WDC65c816", 0xa9, 0x10, "#$1234")]
    [DataRow("WDC65c816", 0xa2, 0x00, "#$1234")]        // ldx
    [DataRow("WDC65c816", 0xa2, 0x10, "#$34")]
    [DataRow("WDC65c816", 0xa2, 0x20, "#$1234")]
    [DataRow("WDC65c816", 0xc2, 0x00, "#$34")]          // rep
    [DataRow("WDC65c816", 0x20, 0x00, "$1234")]         // jsr
    [DataRow("WDC65c816", 0x22, 0x00, "$561234")]       // jsl
    [DataRow("WDC65c816", 0xa5, 0x00, "$34")]
    [DataRow("WDC65c816", 0x80, 0x00, "$0846")]         // bra
    [DataRow("WDC65c02", 0xa9, 0x00, "#$34")]
    [DataRow("WDC65c02", 0x20, 0x00, "$1234")]
    public void OperandText(string name, int opCode, int flags, string expected)
    {
        var cpu = CpuFactory.GetCpu(name);
        var instruction = cpu.GetInstruction([(byte)opCode])!;

        Assert.AreEqual(expected, instruction.Mode.Text(0x561234, 0x810, instruction.OpCode.Count, CpuSettings.FromFlags(cpu.Settings, (byte)flags)));
    }

    [TestMethod]
    public void AnUnknownCpu_SaysWhatThereIs()
    {
        var exception = Assert.ThrowsExactly<ArgumentException>(() => new Emulator(new EmulatorOptions { Cpu = "Z80" }));
        StringAssert.Contains(exception.Message, "WDC65c02");
    }

    [TestMethod]
    [DataRow("WDC65c02")]
    [DataRow("wdc65C02")]
    [DataRow("65c02")]
    public void Names(string name) => Assert.AreEqual("WDC65c02", Get(name).Name);

    // both run something for every opcode, and what the compiler makes is what the disassembler shows
    [TestMethod]
    [DataRow("WDC65c02")]
    [DataRow("WDC65c816")]
    [DataRow("CSG65ce02")]
    public void EveryOpcode_HasAnInstruction(string name)
    {
        var cpu = Get(name);

        for (var i = 0; i < 256; i++)
            Assert.AreEqual((byte)i, cpu.GetInstruction([(byte)i])?.OpCode.Single(), $"${i:X2}");

        foreach (var opCode in cpu.OpCodes.Values)
            foreach (var instruction in opCode.Instructions)
            {
                var shown = cpu.GetInstruction(instruction.OpCode.ToArray())!;

                // two ways to write one, so it's the other that's shown
                if ((opCode.Code, instruction.Mode.Format) is ("JMP", "[{0}]") or ("BRK", "#{0}"))
                    Assert.AreNotEqual(instruction, shown);
                else
                    Assert.AreEqual(instruction, shown);

                Assert.IsTrue(instruction.Documented);
                Assert.AreEqual(opCode.Flow, instruction.Flow);
            }
    }

    // it's what the editor shows for an opcode
    [TestMethod]
    [DataRow("WDC65c02")]
    [DataRow("WDC65c816")]
    [DataRow("CSG65ce02")]
    public void EveryOpcode_SaysWhatItDoes(string name)
    {
        foreach (var opCode in Get(name).OpCodes.Values)
            Assert.AreNotEqual("", opCode.Description, opCode.Code);
    }

    // an immediate's size is from what's known at its address, or else followed from the code before it
    [TestMethod]
    [DataRow("A9 01 00 60", "", "lda #$01 | brk | rts")]
    [DataRow("C2 20 A9 01 00 A2 02", "", "rep #$20 | lda #$0001 | ldx #$02")]
    [DataRow("C2 30 A9 01 00 E2 20 A9 02 A2 03 00", "", "rep #$30 | lda #$0001 | sep #$20 | lda #$02 | ldx #$0003")]
    [DataRow("C2 20 A9 01 00 60 A9 02", "", "rep #$20 | lda #$0001 | rts | lda #$02")]
    [DataRow("A9 01 00 A9 02 00", "0", "lda #$0001 | lda #$0002")]
    [DataRow("C2 20 A9 01 A9 02", "2:8", "rep #$20 | lda #$01 | lda #$02")]
    public void Disassembled_SizesOfImmediates(string bytes, string known, string expected)
    {
        var cpu = Get("WDC65c816");
        var data = bytes.Split(' ').Select(i => Convert.ToByte(i, 16)).ToArray();
        var at = known == "" ? -1 : int.Parse(known.Split(':')[0]);
        var settings = CpuSettings.Unknown(cpu.Settings).With(cpu.Settings[0], known.EndsWith(":8") ? 0 : 1);

        var items = new Decompiler.Decompiler(cpu).Decompile(data, 0x1000, 0x2000, 0, new Dictionary<int, string>(),
            knownSettings: i => i == at ? settings : CpuSettings.Unknown(cpu.Settings)).Items.Values.Where(i => i.HasInstruction);

        Assert.AreEqual(expected, string.Join(" | ", items.Select(i => i.Instruction[(i.Instruction.IndexOf("*/") + 3)..].Trim())));
    }

    // an opcode can be more than one byte, where the first is a prefix. Nothing has one yet
    [TestMethod]
    public void AnOpcodeOfTwoBytes()
    {
        var cpu = new Prefixed();
        Assert.AreEqual("LDA", cpu.GetInstruction([0x42, 0xa5, 0x12])!.Code);
        Assert.AreEqual(3, cpu.GetInstruction([0x42, 0xa5, 0x12])!.Length);
        Assert.AreEqual("WDM", cpu.GetInstruction([0x42, 0x01])!.Code);
        Assert.AreEqual("WDM", cpu.GetInstruction([0x42])!.Code);
        Assert.IsNull(cpu.GetInstruction([0x01]));

        var items = new Decompiler.Decompiler(cpu).Decompile(new byte[] { 0x42, 0xa5, 0x12, 0x42, 0x01 }, 0x1000, 0x2000, 0, null).Items.Values.Where(i => i.HasInstruction);
        CollectionAssert.AreEqual(new[] { "lda $12", "wdm #$01" }, items.Select(i => i.Instruction[(i.Instruction.IndexOf("*/") + 3)..].Trim()).ToArray());
    }

    private sealed class Prefixed() : CpuDefinition("Prefixed",
    [
        new CpuInstruction([0x42], "WDM", AccessMode.Immediate),
        new CpuInstruction([0x42, 0xa5], "LDA", AccessMode.ZeroPage)
    ]);

    // from the flow rather than the opcodes, as the debugger does
    [TestMethod]
    [DataRow("WDC65c02", InstructionFlow.Call, "20")]
    [DataRow("WDC65c02", InstructionFlow.Return, "60")]
    [DataRow("WDC65c02", InstructionFlow.Jump, "4C 6C 7C")]
    [DataRow("WDC65c02", InstructionFlow.SoftwareInterrupt, "00")]
    [DataRow("WDC65c02", InstructionFlow.InterruptReturn, "40")]
    [DataRow("WDC65c02", InstructionFlow.Wait, "CB")]
    [DataRow("WDC65c02", InstructionFlow.Stop, "DB")]
    [DataRow("WDC65c02", InstructionFlow.Branch, "0F 10 1F 2F 30 3F 4F 50 5F 6F 70 7F 80 8F 90 9F AF B0 BF CF D0 DF EF F0 FF")]
    [DataRow("WDC65c816", InstructionFlow.Call, "20 22 FC")]
    [DataRow("WDC65c816", InstructionFlow.Return, "60 6B")]
    [DataRow("WDC65c816", InstructionFlow.Jump, "4C 5C 6C 7C DC")]
    [DataRow("WDC65c816", InstructionFlow.SoftwareInterrupt, "00 02")]
    [DataRow("WDC65c816", InstructionFlow.Branch, "10 30 50 70 80 82 90 B0 D0 F0")]
    public void Flow(string name, InstructionFlow flow, string expected)
    {
        var cpu = Get(name);
        Assert.AreEqual(expected, string.Join(' ', Enumerable.Range(0, 256).Where(i => cpu.GetInstruction([(byte)i])!.Flow == flow).Select(i => $"{i:X2}")));
    }

    [TestMethod]
    [DataRow("WDC65c02", "A9 12", "lda #$12")]
    [DataRow("WDC65c02", "AD 34 12", "lda $1234")]
    [DataRow("WDC65c02", "B1 12", "lda ($12), y")]
    [DataRow("WDC65c02", "D0 FE", "bne $1000")]
    [DataRow("WDC65c02", "0F 12 FD", "bbr0 $12, $1000")]     // back to itself
    [DataRow("WDC65c02", "8F 12 02", "bbs0 $12, $1005")]
    [DataRow("WDC65c02", "03", "nop i")]
    [DataRow("WDC65c02", "FC 34 12", "ldd $1234")]
    [DataRow("WDC65c816", "AF 56 34 12", "lda $123456")]
    [DataRow("WDC65c816", "A3 12", "lda $12, s")]
    [DataRow("WDC65c816", "B3 12", "lda ($12, s), y")]
    [DataRow("WDC65c816", "B7 12", "lda [$12], y")]
    [DataRow("WDC65c816", "DC 34 12", "jml [$1234]")]
    [DataRow("WDC65c816", "82 FD FF", "brl $1000")]
    [DataRow("WDC65c816", "54 34 12", "mvn $12, $34")]
    [DataRow("CSG65ce02", "B2 12", "lda ($12), z")]
    [DataRow("CSG65ce02", "E2 12", "lda ($12, sp), y")]
    [DataRow("CSG65ce02", "D3 FE FF", "lbne $1000")]
    [DataRow("CSG65ce02", "F4 34 12", "phw #$1234")]
    public void Disassembled(string name, string bytes, string expected)
    {
        var data = bytes.Split(' ').Select(i => Convert.ToByte(i, 16)).ToArray();
        var items = new Decompiler.Decompiler(Get(name)).Decompile(data, 0x1000, 0x2000, 0, new Dictionary<int, string>()).Items.Values;

        var line = items.First(i => i.HasInstruction);
        Assert.AreEqual(expected, line.Instruction[(line.Instruction.IndexOf("*/") + 3)..].Trim());
        CollectionAssert.AreEqual(data, line.Data);
    }
}
