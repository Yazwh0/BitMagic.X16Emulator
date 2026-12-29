using BitMagic.Compiler;
using BitMagic.Compiler.Exceptions;
using BitMagic.Compiler.Files;
using BitMagic.Machines;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

// The 65CE02 is only described, there's no emulation. It's here so there's a CPU that isn't one of WDC's
[TestClass]
public class Assemble65ce02
{
    // Each with what ca65 makes of it at $1000, for the 4510 (it doesn't have the 65CE02 on its own)
    private const string Added = @"
cle               ; 02
see               ; 03
inz               ; 1B
dez               ; 3B
phz               ; DB
plz               ; FB
tab               ; 5B
tba               ; 7B
taz               ; 4B
tza               ; 6B
tsy               ; 0B
tys               ; 2B
inw $12           ; E3 12
dew $12           ; C3 12
asw $1234         ; CB 34 12
row $1234         ; EB 34 12
asr               ; 43
asr $12           ; 44 12
asr $12,x         ; 54 12
neg               ; 42
ldz #$12          ; A3 12
ldz $1234         ; AB 34 12
ldz $1234,x       ; BB 34 12
cpz #$12          ; C2 12
cpz $12           ; D4 12
cpz $1234         ; DC 34 12
phw #$1234        ; F4 34 12
phw $1234         ; FC 34 12
rtn #$12          ; 62 12
bsr $1100         ; 63 FE 00
jsr ($1234)       ; 22 34 12
jsr ($1234,x)     ; 23 34 12
lda ($12),z       ; B2 12
sta ($12),z       ; 92 12
lda ($12,sp),y    ; E2 12
sta ($12,sp),y    ; 82 12
stx $1234,y       ; 9B 34 12
sty $1234,x       ; 8B 34 12
lbpl $1000        ; 13 FE FF
lbmi $1000        ; 33 FE FF
lbvc $1000        ; 53 FE FF
lbvs $1000        ; 73 FE FF
lbcc $1000        ; 93 FE FF
lbcs $1000        ; B3 FE FF
lbne $1000        ; D3 FE FF
lbeq $1000        ; F3 FE FF
lbra $1000        ; 83 FE FF
stz $12           ; 64 12
";

    public static IEnumerable<object[]> AddedLines => Added.Split('\n').Select(i => i.Trim()).Where(i => i.Length != 0)
        .Select(i => i.Split(';')).Select(i => new object[] { i[0].Trim(), i[1].Trim() });

    private static async Task<string> Bytes(string code)
    {
        var project = new Project { Code = new StaticTextFile($".org $1000\n{code}", "unittest.bmasm"), Target = Target.Get(null, "65ce02") };
        var result = await new BitMagic.Compiler.Compiler(project, new(), new NullLogger()).Compile();

        Assert.AreEqual(0, result.State.Warnings.Count);
        return string.Join(' ', result.State.Segments.Values.SelectMany(i => i.DefaultProcedure.Values).SelectMany(i => i.Data).SelectMany(i => i.Data).Select(i => $"{i:X2}"));
    }

    [TestMethod]
    [DynamicData(nameof(AddedLines))]
    public async Task MatchesCa65(string code, string expected) => Assert.AreEqual(expected, await Bytes(code));

    // with the machine's names, as the target has a machine too
    [TestMethod]
    public async Task HasThe65C02s() => Assert.AreEqual("A9 12 9C 25 9F 0F 12 FD 80 F6", await Bytes("lda #$12\nstz VERA:CTRL\nbbr0 $12, $1005\nbra $1000"));

    // Z takes the place of (zero page)
    [TestMethod]
    public async Task HasNoZeroPageIndirect() => await Assert.ThrowsAsync<CompilerException>(() => Bytes("lda ($12)"));

    [TestMethod]
    public void HasNoEmulation() => StringAssert.Contains(Assert.ThrowsExactly<ArgumentException>(() => new Emulator(new EmulatorOptions { Cpu = "CSG65ce02" })).Message, "no emulation of a 'CSG65ce02'");
}
