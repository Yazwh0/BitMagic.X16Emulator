using BitMagic.Compiler;
using BitMagic.Compiler.Exceptions;
using BitMagic.Compiler.Files;
using BitMagic.Compiler.Warnings;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

// The 65816, chosen with .cpu
[TestClass]
public class Assemble65816
{
    private static async Task<CompileResult> Build(string code)
    {
        var project = new Project { Code = new StaticTextFile(code, "unittest.bmasm") };
        return await new BitMagic.Compiler.Compiler(project, new(), new NullLogger()).Compile();
    }

    private static Task<CompileResult> Build816(string code) => Build($".machine CommanderX16\n.cpu WDC65c816\n.org $8000\n{code}");

    // the bytes of each line of code
    private static IEnumerable<string> Bytes(CompileResult result) => Lines(result.State.Segments.Values.SelectMany(i => i.DefaultProcedure.Values))
        .OrderBy(i => i.Address).Select(i => string.Join(' ', i.Data.Select(b => $"{b:X2}")));

    private static IEnumerable<Line> Lines(IEnumerable<Procedure> procedures) =>
        procedures.SelectMany(i => i.Data.OfType<Line>().Concat(Lines(i.Procedures)));

    private static async Task<string> Bytes816(string code) => string.Join(" | ", Bytes(await Build816(code)));

    // Every instruction, then the sizes of the registers and of the parameters. The bytes are from ca65
    private const string Everything = @"
.start:
ora #$12              ; 09 12
ora $12               ; 05 12
ora $1234             ; 0D 34 12
ora $123456           ; 0F 56 34 12
ora $12,x             ; 15 12
ora $1234,x           ; 1D 34 12
ora $123456,x         ; 1F 56 34 12
ora $1234,y           ; 19 34 12
ora ($12)             ; 12 12
ora ($12,x)           ; 01 12
ora ($12),y           ; 11 12
ora [$12]             ; 07 12
ora [$12],y           ; 17 12
ora $12,s             ; 03 12
ora ($12,s),y         ; 13 12
and #$12              ; 29 12
and $12               ; 25 12
and $1234             ; 2D 34 12
and $123456           ; 2F 56 34 12
and $12,x             ; 35 12
and $1234,x           ; 3D 34 12
and $123456,x         ; 3F 56 34 12
and $1234,y           ; 39 34 12
and ($12)             ; 32 12
and ($12,x)           ; 21 12
and ($12),y           ; 31 12
and [$12]             ; 27 12
and [$12],y           ; 37 12
and $12,s             ; 23 12
and ($12,s),y         ; 33 12
eor #$12              ; 49 12
eor $12               ; 45 12
eor $1234             ; 4D 34 12
eor $123456           ; 4F 56 34 12
eor $12,x             ; 55 12
eor $1234,x           ; 5D 34 12
eor $123456,x         ; 5F 56 34 12
eor $1234,y           ; 59 34 12
eor ($12)             ; 52 12
eor ($12,x)           ; 41 12
eor ($12),y           ; 51 12
eor [$12]             ; 47 12
eor [$12],y           ; 57 12
eor $12,s             ; 43 12
eor ($12,s),y         ; 53 12
adc #$12              ; 69 12
adc $12               ; 65 12
adc $1234             ; 6D 34 12
adc $123456           ; 6F 56 34 12
adc $12,x             ; 75 12
adc $1234,x           ; 7D 34 12
adc $123456,x         ; 7F 56 34 12
adc $1234,y           ; 79 34 12
adc ($12)             ; 72 12
adc ($12,x)           ; 61 12
adc ($12),y           ; 71 12
adc [$12]             ; 67 12
adc [$12],y           ; 77 12
adc $12,s             ; 63 12
adc ($12,s),y         ; 73 12
lda #$12              ; A9 12
lda $12               ; A5 12
lda $1234             ; AD 34 12
lda $123456           ; AF 56 34 12
lda $12,x             ; B5 12
lda $1234,x           ; BD 34 12
lda $123456,x         ; BF 56 34 12
lda $1234,y           ; B9 34 12
lda ($12)             ; B2 12
lda ($12,x)           ; A1 12
lda ($12),y           ; B1 12
lda [$12]             ; A7 12
lda [$12],y           ; B7 12
lda $12,s             ; A3 12
lda ($12,s),y         ; B3 12
cmp #$12              ; C9 12
cmp $12               ; C5 12
cmp $1234             ; CD 34 12
cmp $123456           ; CF 56 34 12
cmp $12,x             ; D5 12
cmp $1234,x           ; DD 34 12
cmp $123456,x         ; DF 56 34 12
cmp $1234,y           ; D9 34 12
cmp ($12)             ; D2 12
cmp ($12,x)           ; C1 12
cmp ($12),y           ; D1 12
cmp [$12]             ; C7 12
cmp [$12],y           ; D7 12
cmp $12,s             ; C3 12
cmp ($12,s),y         ; D3 12
sbc #$12              ; E9 12
sbc $12               ; E5 12
sbc $1234             ; ED 34 12
sbc $123456           ; EF 56 34 12
sbc $12,x             ; F5 12
sbc $1234,x           ; FD 34 12
sbc $123456,x         ; FF 56 34 12
sbc $1234,y           ; F9 34 12
sbc ($12)             ; F2 12
sbc ($12,x)           ; E1 12
sbc ($12),y           ; F1 12
sbc [$12]             ; E7 12
sbc [$12],y           ; F7 12
sbc $12,s             ; E3 12
sbc ($12,s),y         ; F3 12
sta $12               ; 85 12
sta $1234             ; 8D 34 12
sta $123456           ; 8F 56 34 12
sta $12,x             ; 95 12
sta $1234,x           ; 9D 34 12
sta $123456,x         ; 9F 56 34 12
sta $1234,y           ; 99 34 12
sta ($12)             ; 92 12
sta ($12,x)           ; 81 12
sta ($12),y           ; 91 12
sta [$12]             ; 87 12
sta [$12],y           ; 97 12
sta $12,s             ; 83 12
sta ($12,s),y         ; 93 12
asl                   ; 0A
asl $12               ; 06 12
asl $1234             ; 0E 34 12
asl $12,x             ; 16 12
asl $1234,x           ; 1E 34 12
rol                   ; 2A
rol $12               ; 26 12
rol $1234             ; 2E 34 12
rol $12,x             ; 36 12
rol $1234,x           ; 3E 34 12
lsr                   ; 4A
lsr $12               ; 46 12
lsr $1234             ; 4E 34 12
lsr $12,x             ; 56 12
lsr $1234,x           ; 5E 34 12
ror                   ; 6A
ror $12               ; 66 12
ror $1234             ; 6E 34 12
ror $12,x             ; 76 12
ror $1234,x           ; 7E 34 12
dec                   ; 3A
dec $12               ; C6 12
dec $1234             ; CE 34 12
dec $12,x             ; D6 12
dec $1234,x           ; DE 34 12
inc                   ; 1A
inc $12               ; E6 12
inc $1234             ; EE 34 12
inc $12,x             ; F6 12
inc $1234,x           ; FE 34 12
bit #$12              ; 89 12
bit $12               ; 24 12
bit $1234             ; 2C 34 12
bit $12,x             ; 34 12
bit $1234,x           ; 3C 34 12
trb $12               ; 14 12
trb $1234             ; 1C 34 12
tsb $12               ; 04 12
tsb $1234             ; 0C 34 12
stz $12               ; 64 12
stz $1234             ; 9C 34 12
stz $12,x             ; 74 12
stz $1234,x           ; 9E 34 12
cpx #$12              ; E0 12
cpx $12               ; E4 12
cpx $1234             ; EC 34 12
cpy #$12              ; C0 12
cpy $12               ; C4 12
cpy $1234             ; CC 34 12
ldx #$12              ; A2 12
ldx $12               ; A6 12
ldx $1234             ; AE 34 12
ldx $12,y             ; B6 12
ldx $1234,y           ; BE 34 12
ldy #$12              ; A0 12
ldy $12               ; A4 12
ldy $1234             ; AC 34 12
ldy $12,x             ; B4 12
ldy $1234,x           ; BC 34 12
stx $12               ; 86 12
stx $1234             ; 8E 34 12
stx $12,y             ; 96 12
sty $12               ; 84 12
sty $1234             ; 8C 34 12
sty $12,x             ; 94 12
.near:
bpl -near             ; 10 FE
.near:
bmi -near             ; 30 FE
.near:
bvc -near             ; 50 FE
.near:
bvs -near             ; 70 FE
.near:
bra -near             ; 80 FE
.near:
bcc -near             ; 90 FE
.near:
bcs -near             ; B0 FE
.near:
bne -near             ; D0 FE
.near:
beq -near             ; F0 FE
brl start             ; 82 2F FE
brl end               ; 82 E7 00
per start             ; 62 29 FE
per end               ; 62 E1 00
jmp $1234             ; 4C 34 12
jmp ($1234)           ; 6C 34 12
jmp ($1234,x)         ; 7C 34 12
jml $123456           ; 5C 56 34 12
jml [$1234]           ; DC 34 12
jml end               ; 5C BB 82 00
jsr $1234             ; 20 34 12
jsr ($1234,x)         ; FC 34 12
jsl $123456           ; 22 56 34 12
rts                   ; 60
rtl                   ; 6B
brk                   ; 00
cop #$12              ; 02 12
rti                   ; 40
wai                   ; CB
stp                   ; DB
pea $1234             ; F4 34 12
pei ($12)             ; D4 12
pha                   ; 48
phb                   ; 8B
phd                   ; 0B
phk                   ; 4B
php                   ; 08
phx                   ; DA
phy                   ; 5A
pla                   ; 68
plb                   ; AB
pld                   ; 2B
plp                   ; 28
plx                   ; FA
ply                   ; 7A
tax                   ; AA
tay                   ; A8
txa                   ; 8A
tya                   ; 98
txy                   ; 9B
tyx                   ; BB
tsx                   ; BA
txs                   ; 9A
tcd                   ; 5B
tdc                   ; 7B
tcs                   ; 1B
tsc                   ; 3B
clc                   ; 18
sec                   ; 38
cli                   ; 58
sei                   ; 78
clv                   ; B8
cld                   ; D8
sed                   ; F8
xba                   ; EB
xce                   ; FB
inx                   ; E8
iny                   ; C8
dex                   ; CA
dey                   ; 88
nop                   ; EA
wdm #$12              ; 42 12
mvp $12,$34           ; 44 34 12
mvn $12,$34           ; 54 34 12
rep #$30              ; C2 30
lda #$1234            ; A9 34 12
ldx #$1234            ; A2 34 12
ldy #$1               ; A0 01 00
cpx #$1234            ; E0 34 12
cpy #$1234            ; C0 34 12
bit #$1234            ; 89 34 12
adc #$1               ; 69 01 00
lda #<end             ; A9 BB 00
lda #>end             ; A9 82 00
lda #^end             ; A9 00 00
ldx #end              ; A2 BB 82
sep #$20              ; E2 20
lda #$12              ; A9 12
ldx #$1234            ; A2 34 12
.a16
lda #$12              ; A9 12 00
.a8
.i8
lda #$12              ; A9 12
ldy #$12              ; A0 12
rep #$20              ; C2 20
lda #$12              ; A9 12 00
ldy #$12              ; A0 12
sep #$30              ; E2 30
lda #$ff              ; A9 FF
lda.b $12             ; A5 12
lda.w $12             ; AD 12 00
lda.l $12             ; AF 12 00 00
lda.w $12,x           ; BD 12 00
lda.l $1234,x         ; BF 34 12 00
lda.w end             ; AD BB 82
lda.l end             ; AF BB 82 00
sta.b $12             ; 85 12
sta.w $12             ; 8D 12 00
sta.l $12             ; 8F 12 00 00
sta.w $12,x           ; 9D 12 00
sta.l $1234,x         ; 9F 34 12 00
sta.w end             ; 8D BB 82
sta.l end             ; 8F BB 82 00
adc.b $12             ; 65 12
adc.w $12             ; 6D 12 00
adc.l $12             ; 6F 12 00 00
adc.w $12,x           ; 7D 12 00
adc.l $1234,x         ; 7F 34 12 00
adc.w end             ; 6D BB 82
adc.l end             ; 6F BB 82 00
ldx.w $12,y           ; BE 12 00
inc.w $12             ; EE 12 00
.end:
nop                   ; EA
";

    [TestMethod]
    public async Task EveryInstruction_MatchesCa65()
    {
        var expected = Everything.Split('\n').Select(i => i.Trim()).Where(i => i.Contains(';')).ToArray();
        var actual = Bytes(await Build816(Everything)).ToArray();

        Assert.AreEqual(expected.Length, actual.Length);
        for (var i = 0; i < expected.Length; i++)
            Assert.AreEqual(expected[i].Split(';')[1].Trim(), actual[i], expected[i]);
    }

    [TestMethod]
    public async Task RepAndSep_SetTheSizes() => Assert.AreEqual("A9 01 | C2 20 | A9 01 00 | A2 01 | C2 10 | A2 01 00 | E2 30 | A9 01 | A2 01",
        await Bytes816("lda #1\nrep #$20\nlda #1\nldx #1\nrep #$10\nldx #1\nsep #$30\nlda #1\nldx #1"));

    [TestMethod]
    public async Task Rep_TakesAConstant() => Assert.AreEqual("C2 20 | A9 01 00",
        await Bytes816(".const WIDE_A = $20\nrep #WIDE_A\nlda #1"));

    [TestMethod]
    public async Task EachProcStartsAt8Bit() => Assert.AreEqual("A9 01 | A9 01 00",
        await Bytes816(".a16\n.proc one\nlda #1\n.a16\n.endproc\nlda #1"));

    [TestMethod]
    public async Task AZeroPageSegment_HasItsOwnSizes() => Assert.AreEqual("A9 01 00 | A9 01",
        await Bytes816(".segment zp $20 _ zp.bin\n.a16\nlda #1\n.endsegment\nlda #1"));

    [TestMethod]
    public async Task ALaterLabel_IsTheSizeOfTheRegister() => Assert.AreEqual("A2 03 80 | EA",
        await Bytes816(".i16\nldx #later\n.later:\nnop"));

    [TestMethod]
    public async Task Rep_WithALaterValue_Warns()
    {
        var result = await Build816("rep #later\nlda #1\n.const later = $20");

        Assert.AreEqual("C2 20 | A9 01", string.Join(" | ", Bytes(result)));
        Assert.AreEqual(1, result.State.Warnings.OfType<UnknownCpuSettingWarning>().Count());
    }

    [TestMethod]
    public async Task TooBigForTheRegister_SaysSo()
    {
        var exception = await Assert.ThrowsExactlyAsync<CannotCompileException>(() => Build816("lda #$1234"));
        StringAssert.Contains(exception.Message, "A is 8 bit here");

        exception = await Assert.ThrowsExactlyAsync<CannotCompileException>(() => Build816(".a16\nldx #$1234"));
        StringAssert.Contains(exception.Message, "X/Y is 8 bit here");
    }

    [TestMethod]
    [DataRow("bbr0 $12, there")]
    [DataRow("rmb0 $12")]
    [DataRow("ldd $1234")]
    public async Task OnlyOnThe65C02(string code) => await Assert.ThrowsExactlyAsync<CompilerUnknownOpcode>(() => Build816(code));

    // the order of .cpu and .machine doesn't matter, and the machine keeps its names
    [TestMethod]
    [DataRow(".machine CommanderX16\n.cpu WDC65c816")]
    [DataRow(".cpu WDC65c816\n.machine CommanderX16")]
    [DataRow(".cpu 65C816\n.machine CommanderX16")]
    public async Task WithTheMachine(string directives)
    {
        var result = await Build($"{directives}\nlda [$12]\nlda VERA:CTRL");

        Assert.AreEqual("A7 12 | AD 25 9F", string.Join(" | ", Bytes(result)));
        Assert.AreEqual("WDC65c816", result.State.Cpu.Name);
        Assert.AreEqual("CommanderX16", result.Project.Target.Machine.Name);
    }

    [TestMethod]
    public async Task TheMachinesCpu_IsThe65C02() => Assert.AreEqual("WDC65c02", (await Build(".machine CommanderX16\nnop")).State.Cpu.Name);

    [TestMethod]
    public async Task TheCpu_CantChange() => await Assert.ThrowsAsync<CompilerException>(() => Build816(".cpu WDC65c02"));

    [TestMethod]
    public async Task AnUnknownCpu_SaysSo() => await Assert.ThrowsExactlyAsync<CpuNotKnownException>(() => Build(".cpu 6502"));

    [TestMethod]
    public async Task RegisterSizes_ArentForThe65C02() => await Assert.ThrowsAsync<CompilerException>(() => Build(".machine CommanderX16\n.a16"));

    // a size works on any CPU
    [TestMethod]
    public async Task ParameterSize_On65C02()
    {
        Assert.AreEqual("A5 12 | A5 12 | AD 12 00 | BD 12 00 | 4C 0E 08",
            string.Join(" | ", Bytes(await Build(".machine CommanderX16\nlda $12\nlda.b $12\nlda.w $12\nLDA.W $12,x\njmp.w next\n.next:"))));

        await Assert.ThrowsExactlyAsync<CannotCompileException>(() => Build(".machine CommanderX16\nlda.l $12"));
        await Assert.ThrowsExactlyAsync<CompilerUnknownOpcode>(() => Build(".machine CommanderX16\nlda.q $12"));
    }

    // the template engine has to know which lines are code and which are C#
    [TestMethod]
    public async Task Template()
    {
        var template = await BitMagic.X16Emulator.TestHelper.X16TestTemplate.Build(new Dictionary<string, string>
        {
            ["main.bmasm"] = ".machine CommanderX16\n.cpu WDC65c816\nrep #$20\nfor (var i = 1; i < 3; i++)\n{\n    lda.l @(i)\n    pha\n    xba\n}\n"
        });

        var code = template.Source.Code.Split('\n').Select(i => i.Trim()).Where(i => i.Length != 0 && i[0] != ';').ToArray();
        CollectionAssert.AreEqual(new[] { ".machine CommanderX16", ".cpu WDC65c816", "rep #$20", "lda.l 1", "pha", "xba", "lda.l 2", "pha", "xba" }, code);
    }
}
