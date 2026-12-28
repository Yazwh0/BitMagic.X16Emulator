using BitMagic.Common;
using BitMagic.Compiler;
using BitMagic.Compiler.Files;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

// .struct / .endstruct, struct instances with .padvar, .var and .constvar, and their field names.
[TestClass]
public class Structs
{
    private const string Header = /*lang=bmasm*/ @"
            .machine CommanderX16R40
            .org $810
";

    private const string Sprite = /*lang=bmasm*/ @"
        .struct Sprite
            .padvar ushort x
            .padvar ushort y
            .padvar byte frame
            .padvar byte[4] flags
        .endstruct
";

    private static async Task<CompileResult> Compile(string code)
    {
        var project = new Project { Code = new StaticTextFile(Header + code, "unittest.bmasm") };
        var compiler = new BitMagic.Compiler.Compiler(project, new(), new NullLogger());
        return await compiler.Compile();
    }

    private static async Task<string> CompileFails(string code)
    {
        try
        {
            await Compile(code);
        }
        catch (Exception e)
        {
            return e.Message;
        }

        Assert.Fail("Expected the code not to compile.");
        return null!;
    }

    private static IAsmVariable Find(CompileResult result, string fullName)
    {
        foreach (var (name, value) in result.State.Globals.GetChildVariables("App"))
        {
            if (name == fullName)
                return value;
        }

        Assert.Fail($"'{fullName}' isn't defined.");
        return null!;
    }

    private static int Value(CompileResult result, string fullName) => Find(result, fullName).Value;

    // the output from $810 (it has a 2 byte header, then starts at $801)
    private static byte[] Code(CompileResult result) => result.Data["Main"].ToArray()[(2 + 0x810 - 0x801)..];

    // ---------------------------------------------------------------------------------------
    // Layout

    [TestMethod]
    public async Task Definition_EmitsNothing()
    {
        var result = await Compile(Sprite + @"
            lda #1");

        CollectionAssert.AreEqual(new byte[] { 0xA9, 0x01 }, Code(result));
    }

    [TestMethod]
    public async Task Definition_SizeAndOffsets()
    {
        var result = await Compile(Sprite + @"
            stp");

        Assert.AreEqual(9, Value(result, "App:Main:Sprite:structsize"));
        Assert.AreEqual(9, Value(result, "App:Main:Sprite"));
        Assert.AreEqual(0, Value(result, "App:Main:Sprite:x"));
        Assert.AreEqual(2, Value(result, "App:Main:Sprite:y"));
        Assert.AreEqual(4, Value(result, "App:Main:Sprite:frame"));
        Assert.AreEqual(5, Value(result, "App:Main:Sprite:flags"));
    }

    [TestMethod]
    public async Task Offsets_UsableAsImmediates()
    {
        var result = await Compile(Sprite + @"
            ldy #Sprite:frame
            lda #Sprite:structsize * 2");

        CollectionAssert.AreEqual(new byte[] { 0xA0, 0x04, 0xA9, 18 }, Code(result));
    }

    // ---------------------------------------------------------------------------------------
    // Instances

    [TestMethod]
    public async Task Padvar_ReservesTheSize()
    {
        var result = await Compile(Sprite + @"
            .padvar Sprite player
            .padvar byte after
            stp");

        Assert.AreEqual(0x810, Value(result, "App:Main:player"));
        Assert.AreEqual(0x819, Value(result, "App:Main:after"));
    }

    [TestMethod]
    public async Task Padvar_FieldsHaveNames()
    {
        var result = await Compile(Sprite + @"
            .padvar Sprite player
            stp");

        Assert.AreEqual(0x810, Value(result, "App:Main:player:x"));
        Assert.AreEqual(0x812, Value(result, "App:Main:player:y"));
        Assert.AreEqual(0x814, Value(result, "App:Main:player:frame"));
        Assert.AreEqual(0x815, Value(result, "App:Main:player:flags"));

        var flags = Find(result, "App:Main:player:flags");
        Assert.AreEqual(VariableDataType.Byte, flags.VariableDataType);
        Assert.IsTrue(flags.Array);
        Assert.AreEqual(4, flags.Length);

        var player = (AsmVariable)Find(result, "App:Main:player");
        Assert.AreEqual(VariableDataType.Struct, player.VariableDataType);
        Assert.AreEqual("Sprite", player.Struct!.Name);
        Assert.IsFalse(player.HideInVariables);
        Assert.IsTrue(((AsmVariable)flags).HideInVariables);
    }

    [TestMethod]
    public async Task Fields_UsedInCode()
    {
        var result = await Compile(Sprite + @"
            jmp start
            .padvar Sprite player
        .start:
            lda player:frame
            sta player:x + 1");

        // player at $813, after the jmp
        CollectionAssert.AreEqual(new byte[] { 0xAD, 0x17, 0x08, 0x8D, 0x14, 0x08 }, Code(result)[12..]);
    }

    [TestMethod]
    public async Task Fields_ForwardReference()
    {
        var result = await Compile(Sprite + @"
            lda player:frame
            stp
            .padvar Sprite player");

        CollectionAssert.AreEqual(new byte[] { 0xAD, 0x18, 0x08 }, Code(result)[..3]);
    }

    [TestMethod]
    public async Task Fields_NamedLikeRegisters()
    {
        var result = await Compile(@"
        .struct Point
            .padvar byte x
            .padvar byte y
            .padvar byte a
        .endstruct
            jmp start
            .padvar Point p
        .start:
            lda p:x
            lda p:x,x
            lda p:y,y
            asl p:a");

        // p at $813
        CollectionAssert.AreEqual(new byte[] {
            0xAD, 0x13, 0x08,   // lda abs
            0xBD, 0x13, 0x08,   // lda abs,x
            0xB9, 0x14, 0x08,   // lda abs,y
            0x0E, 0x15, 0x08    // asl abs
        }, Code(result)[6..]);
    }

    [TestMethod]
    public async Task Array_ReservesEveryElement()
    {
        var result = await Compile(Sprite + @"
            .padvar Sprite[8] enemies
            .padvar byte after
            stp");

        Assert.AreEqual(0x810 + 72, Value(result, "App:Main:after"));

        // fields are element 0's
        Assert.AreEqual(0x814, Value(result, "App:Main:enemies:frame"));

        var enemies = Find(result, "App:Main:enemies");
        Assert.IsTrue(enemies.Array);
        Assert.AreEqual(8, enemies.Length);
    }

    [TestMethod]
    public async Task Array_ElementByIndex()
    {
        var result = await Compile(Sprite + @"
            jmp start
            .padvar Sprite[8] enemies
        .start:
            lda enemies:frame + Sprite:structsize * 3");

        // enemies at $813, element 3's frame at $813 + 27 + 4
        CollectionAssert.AreEqual(new byte[] { 0xAD, 0x32, 0x08 }, Code(result)[(3 + 72)..]);
    }

    [TestMethod]
    public async Task Nested_FieldsChain()
    {
        var result = await Compile(@"
        .struct Point
            .padvar byte x
            .padvar byte y
        .endstruct
        .struct Thing
            .padvar byte id
            .padvar Point pos
        .endstruct
            .padvar Thing t
            stp");

        Assert.AreEqual(3, Value(result, "App:Main:Thing:structsize"));
        Assert.AreEqual(1, Value(result, "App:Main:Thing:pos"));
        Assert.AreEqual(2, Value(result, "App:Main:Thing:pos:y"));
        Assert.AreEqual(0x811, Value(result, "App:Main:t:pos"));
        Assert.AreEqual(0x812, Value(result, "App:Main:t:pos:y"));
        Assert.AreEqual(VariableDataType.Struct, Find(result, "App:Main:t:pos").VariableDataType);
    }

    [TestMethod]
    public async Task Pointer_IsTwoBytes()
    {
        var result = await Compile(Sprite + @"
            .padvar Sprite ptr current
            .padvar byte after
            stp");

        Assert.AreEqual(0x812, Value(result, "App:Main:after"));

        var current = (AsmVariable)Find(result, "App:Main:current");
        Assert.AreEqual(VariableDataType.StructPtr, current.VariableDataType);
        Assert.AreEqual("Sprite", current.Struct!.Name);
    }

    [TestMethod]
    public async Task Pointer_ToItsOwnType()
    {
        var result = await Compile(@"
        .struct Node
            .padvar byte value
            .padvar Node ptr next
        .endstruct
            .padvar Node head
            stp");

        Assert.AreEqual(3, Value(result, "App:Main:Node:structsize"));
        Assert.AreEqual(VariableDataType.StructPtr, Find(result, "App:Main:head:next").VariableDataType);
    }

    [TestMethod]
    public async Task Pointer_HasNoFields()
    {
        var message = await CompileFails(Sprite + @"
            .padvar Sprite ptr current
            lda current:frame");

        StringAssert.Contains(message, "current:frame");
        StringAssert.Contains(message, "ldy #Sprite:frame");
    }

    [TestMethod]
    public async Task Pointer_UsedWithOffsets()
    {
        var result = await Compile(Sprite + @"
        .segment zp $22
            .padvar Sprite ptr current
        .endsegment
            ldy #Sprite:frame
            lda (current),y");

        CollectionAssert.AreEqual(new byte[] { 0xA0, 0x04, 0xB1, 0x22 }, Code(result));
    }

    [TestMethod]
    public async Task ZeroPage_StructDefinedOutside()
    {
        var result = await Compile(Sprite + @"
        .segment zp $22
            .padvar Sprite zsprite
        .endsegment
            lda zsprite:frame");

        CollectionAssert.AreEqual(new byte[] { 0xA5, 0x26 }, Code(result));
    }

    // ---------------------------------------------------------------------------------------
    // Scopes and visibility

    [TestMethod]
    public async Task InsideProc_ScopedToIt()
    {
        var result = await Compile(@"
        .proc game
        .struct Point
            .padvar byte x
            .padvar byte y
        .endstruct
            .padvar Point p
            lda p:y
            rts
        .endproc");

        Assert.AreEqual(2, Value(result, "App:Main:game:Point:structsize"));
        Assert.AreEqual(0x811, Value(result, "App:Main:game:p:y"));
    }

    [TestMethod]
    public async Task FromAnotherProc_FullPath()
    {
        var result = await Compile(Sprite + @"
            jmp other
        .proc game
            .padvar Sprite player
            rts
        .endproc
        .proc other
            lda game:player:frame
            rts
        .endproc");

        // player at $813
        CollectionAssert.AreEqual(new byte[] { 0xAD, 0x17, 0x08 }, Code(result)[(3 + 9 + 1)..(3 + 9 + 4)]);
    }

    [TestMethod]
    public async Task PrivateStruct_NotUsableOutsideItsScope()
    {
        var message = await CompileFails(@"
        .scope lib
        .struct private Point
            .padvar byte x
        .endstruct
        .endscope
            .padvar Point p");

        StringAssert.Contains(message, "Point");
    }

    [TestMethod]
    public async Task PrivateStruct_UsableInItsScope()
    {
        var result = await Compile(@"
        .scope lib
        .struct private Point
            .padvar byte x
        .endstruct
            .padvar Point p
        .endscope
            stp");

        Assert.AreEqual(0x810, Value(result, "App:lib:p"));
    }

    // ---------------------------------------------------------------------------------------
    // .var with values

    [TestMethod]
    public async Task Var_ValuesInFieldOrder()
    {
        var result = await Compile(Sprite + @"
            .var Sprite player = $1234, 20, 3, 1, 2, 3, 4");

        CollectionAssert.AreEqual(new byte[] { 0x34, 0x12, 20, 0, 3, 1, 2, 3, 4 }, Code(result));
    }

    [TestMethod]
    public async Task Var_MissingValuesAreZero()
    {
        var result = await Compile(Sprite + @"
            .var Sprite player = 1, 2
            .byte $ff");

        CollectionAssert.AreEqual(new byte[] { 1, 0, 2, 0, 0, 0, 0, 0, 0, 0xFF }, Code(result));
    }

    [TestMethod]
    public async Task Var_NoValues()
    {
        var result = await Compile(Sprite + @"
            .var Sprite player
            .byte $ff");

        CollectionAssert.AreEqual(new byte[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0xFF }, Code(result));
        Assert.AreEqual(0x814, Value(result, "App:Main:player:frame"));
    }

    [TestMethod]
    public async Task Var_TooManyValues()
    {
        var message = await CompileFails(Sprite + @"
            .var Sprite player = 1, 2, 3, 4, 5, 6, 7, 8");

        StringAssert.Contains(message, "Too many values");
    }

    [TestMethod]
    public async Task Var_ArrayFlat()
    {
        var result = await Compile(@"
        .struct Point
            .padvar byte x
            .padvar byte y
        .endstruct
            .var Point[3] points = 1, 2, 3, 4, 5");

        CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4, 5, 0 }, Code(result));
    }

    [TestMethod]
    public async Task Var_ArrayGroups_EachZeroFills()
    {
        var result = await Compile(Sprite + @"
            .var Sprite[2] enemies = (10, 20, 1), (50, 60, 2)");

        CollectionAssert.AreEqual(new byte[] {
            10, 0, 20, 0, 1, 0, 0, 0, 0,
            50, 0, 60, 0, 2, 0, 0, 0, 0 }, Code(result));
    }

    [TestMethod]
    public async Task Var_BracketedExpressionIsAValue()
    {
        var result = await Compile(@"
        .struct Point
            .padvar byte x
            .padvar byte y
        .endstruct
            .var Point p = (1 + 2) * 2, 4");

        CollectionAssert.AreEqual(new byte[] { 6, 4 }, Code(result));
    }

    [TestMethod]
    public async Task Var_NestedGroup()
    {
        var result = await Compile(@"
        .struct Point
            .padvar byte x
            .padvar byte y
        .endstruct
        .struct Thing
            .padvar Point pos
            .padvar byte id
        .endstruct
            .var Thing t = (5, 6), 7
            .var Thing u = (5), 7");

        // '(5)' is an expression, so u is flat: pos.x 5, pos.y 7
        CollectionAssert.AreEqual(new byte[] { 5, 6, 7, 5, 7, 0 }, Code(result));
    }

    [TestMethod]
    public async Task Var_ArrayFieldGroup()
    {
        var result = await Compile(Sprite + @"
            .var Sprite player = 1, 2, 3, (8, 9)");

        // flags takes the group, and zero fills the rest of it
        CollectionAssert.AreEqual(new byte[] { 1, 0, 2, 0, 3, 8, 9, 0, 0 }, Code(result));
    }

    [TestMethod]
    public async Task Var_StringField()
    {
        var result = await Compile(@"
        .struct Named
            .padvar string[6] name
            .padvar byte id
        .endstruct
            .var Named n = ""abc"", 9");

        CollectionAssert.AreEqual(new byte[] { (byte)'a', (byte)'b', (byte)'c', 0, 0, 0, 9 }, Code(result));
    }

    [TestMethod]
    public async Task Var_ForwardReferenceInAValue()
    {
        var result = await Compile(@"
        .struct Link
            .padvar ushort target
        .endstruct
            .var Link l = later
        .later:
            stp");

        CollectionAssert.AreEqual(new byte[] { 0x12, 0x08, 0xDB }, Code(result));
    }

    // ---------------------------------------------------------------------------------------
    // .constvar, a struct over a fixed address

    [TestMethod]
    public async Task Constvar_OverAFixedAddress()
    {
        var result = await Compile(@"
        .struct Regs
            .padvar byte ADDRx_L
            .padvar byte ADDRx_M
            .padvar byte ADDRx_H
            .padvar byte DATA0
        .endstruct
            .constvar Regs V = $9F20
            stz V:ADDRx_L
            lda V:DATA0");

        CollectionAssert.AreEqual(new byte[] { 0x9C, 0x20, 0x9F, 0xAD, 0x23, 0x9F }, Code(result));

        var v = (AsmVariable)Find(result, "App:Main:V");
        Assert.IsTrue(v.HideInVariables);
    }

    [TestMethod]
    public async Task Constvar_ForwardAddress()
    {
        var result = await Compile(@"
        .struct Regs
            .padvar byte a
            .padvar byte b
        .endstruct
            .constvar Regs V = base
            lda V:b
        .const base = $9F20");

        CollectionAssert.AreEqual(new byte[] { 0xAD, 0x21, 0x9F }, Code(result));
    }

    // ---------------------------------------------------------------------------------------
    // Errors

    [TestMethod]
    public async Task Error_CodeInsideStruct()
    {
        StringAssert.Contains(await CompileFails(@"
        .struct Bad
            lda #1
        .endstruct"), "Only '.padvar' fields");

        StringAssert.Contains(await CompileFails(@"
        .struct Bad
            .byte 1
        .endstruct"), "Only '.padvar' fields");

        StringAssert.Contains(await CompileFails(@"
        .struct Bad
        .label:
        .endstruct"), "Only '.padvar' fields");
    }

    [TestMethod]
    public async Task Error_Unclosed()
    {
        StringAssert.Contains(await CompileFails(@"
        .struct Open
            .padvar byte x"), "no '.endstruct'");
    }

    [TestMethod]
    public async Task Error_UnmatchedEnd()
    {
        StringAssert.Contains(await CompileFails(@"
        .endstruct"), "without a '.struct'");
    }

    [TestMethod]
    public async Task Error_Empty()
    {
        StringAssert.Contains(await CompileFails(@"
        .struct Empty
        .endstruct"), "no fields");
    }

    [TestMethod]
    public async Task Error_ContainsItself()
    {
        StringAssert.Contains(await CompileFails(@"
        .struct Loop
            .padvar Loop inner
        .endstruct"), "can't contain itself");
    }

    [TestMethod]
    public async Task Error_UnknownType()
    {
        StringAssert.Contains(await CompileFails(@"
            .padvar Nothing n"), "Nothing");
    }

    [TestMethod]
    public async Task Error_NotAStruct()
    {
        StringAssert.Contains(await CompileFails(@"
        .const Nothing = 5
            .padvar Nothing n"), "isn't a struct");
    }

    [TestMethod]
    public async Task Error_FieldCalledStructsize()
    {
        StringAssert.Contains(await CompileFails(@"
        .struct Bad
            .padvar byte structsize
        .endstruct"), "'structsize'");
    }

    // a field can be called size, eg the size of a sprite
    [TestMethod]
    public async Task FieldCalledSize()
    {
        var result = await Compile(@"
        .struct SpriteAttr
            .padvar ushort address
            .padvar ushort x
            .padvar ushort y
            .padvar byte   flags
            .padvar byte   size
        .endstruct
            stp");

        Assert.AreEqual(7, Value(result, "App:Main:SpriteAttr:size"));
        Assert.AreEqual(8, Value(result, "App:Main:SpriteAttr:structsize"));
    }

    [TestMethod]
    public async Task Error_DuplicateField()
    {
        StringAssert.Contains(await CompileFails(@"
        .struct Bad
            .padvar byte x
            .padvar byte x
        .endstruct"), "already has a field");
    }

    [TestMethod]
    public async Task Error_Nested()
    {
        StringAssert.Contains(await CompileFails(@"
        .struct Outer
        .struct Inner
        .endstruct"), "Only '.padvar' fields");
    }

    [TestMethod]
    public async Task Error_InstanceAndProcSameName()
    {
        StringAssert.Contains(await CompileFails(Sprite + @"
            .padvar Sprite thing
        .proc thing
            rts
        .endproc"), "same name");

        StringAssert.Contains(await CompileFails(Sprite + @"
        .proc thing
            rts
        .endproc
            .padvar Sprite thing"), "thing");
    }

    [TestMethod]
    public async Task Error_BuiltInName()
    {
        StringAssert.Contains(await CompileFails(@"
        .struct byte
            .padvar byte x
        .endstruct"), "built in type");
    }

    [TestMethod]
    public async Task Error_PrivateField()
    {
        StringAssert.Contains(await CompileFails(@"
        .struct Bad
            .padvar private byte x
        .endstruct"), "always public");
    }

    // ---------------------------------------------------------------------------------------
    // Unions

    [TestMethod]
    public async Task Union_FieldsShareAnOffset()
    {
        var result = await Compile(@"
        .struct Value
            .padvar byte kind
            .union
                .padvar byte  small
                .padvar ushort big
                .padvar byte[3] bytes
            .endunion
            .padvar byte after
        .endstruct
            stp");

        Assert.AreEqual(1, Value(result, "App:Main:Value:small"));
        Assert.AreEqual(1, Value(result, "App:Main:Value:big"));
        Assert.AreEqual(1, Value(result, "App:Main:Value:bytes"));
        Assert.AreEqual(4, Value(result, "App:Main:Value:after"));
        Assert.AreEqual(5, Value(result, "App:Main:Value:structsize"));
    }

    [TestMethod]
    public async Task Union_InstanceFields()
    {
        var result = await Compile(@"
        .struct Value
            .union
                .padvar byte  small
                .padvar ushort big
            .endunion
        .endstruct
            .padvar Value v
            .padvar byte after
            stp");

        Assert.AreEqual(0x810, Value(result, "App:Main:v:small"));
        Assert.AreEqual(0x810, Value(result, "App:Main:v:big"));
        Assert.AreEqual(0x812, Value(result, "App:Main:after"));
    }

    [TestMethod]
    public async Task Union_VarValueGoesToTheFirstField()
    {
        var result = await Compile(@"
        .struct Value
            .padvar byte kind
            .union
                .padvar ushort big
                .padvar byte  small
            .endunion
            .padvar byte after
        .endstruct
            .var Value v = 1, $1234, 9");

        CollectionAssert.AreEqual(new byte[] { 1, 0x34, 0x12, 9 }, Code(result));
    }

    [TestMethod]
    public async Task Union_Errors()
    {
        StringAssert.Contains(await CompileFails(@"
            .union
            .endunion"), "inside a '.struct'");

        StringAssert.Contains(await CompileFails(@"
        .struct S
            .union
            .union
        .endstruct"), "another union");

        StringAssert.Contains(await CompileFails(@"
        .struct S
            .padvar byte x
            .union
        .endstruct"), "no '.endunion'");

        StringAssert.Contains(await CompileFails(@"
        .struct S
            .padvar byte x
            .union
            .endunion
        .endstruct"), "no fields");

        StringAssert.Contains(await CompileFails(@"
        .struct S
            .padvar byte x
            .endunion
        .endstruct"), "without a '.union'");
    }

    // ---------------------------------------------------------------------------------------
    // The machine's registers

    [TestMethod]
    public async Task Machine_VeraRegisters()
    {
        var result = await Compile(@"
            stz VERA:ADDRx_L
            lda VERA:DATA0
            sta VERA:CTRL
            lda VERA:L1_HSCROLL_H
            lda VERA:SPI_CTRL");

        CollectionAssert.AreEqual(new byte[] {
            0x9C, 0x20, 0x9F,
            0xAD, 0x23, 0x9F,
            0x8D, 0x25, 0x9F,
            0xAD, 0x38, 0x9F,
            0xAD, 0x3F, 0x9F }, Code(result));
    }

    [TestMethod]
    public async Task Machine_VeraDcselBanksShareAnAddress()
    {
        var result = await Compile(@"
            lda VERA:DC_VIDEO
            lda VERA:DC_HSTART
            lda VERA:FX_CTRL
            lda VERA:FX_POLY_FILL_H
            lda VERA:SCANLINE_L");

        CollectionAssert.AreEqual(new byte[] {
            0xAD, 0x29, 0x9F,
            0xAD, 0x29, 0x9F,
            0xAD, 0x29, 0x9F,
            0xAD, 0x2C, 0x9F,
            0xAD, 0x28, 0x9F }, Code(result));

        Assert.AreEqual(32, Value(result, "App:VeraRegisters:structsize"));
    }

    [TestMethod]
    public async Task Machine_ViaRegisters()
    {
        var result = await Compile(@"
            lda VIA1:PRB
            sta VIA1:IER
            lda VIA1:T1L_H");

        CollectionAssert.AreEqual(new byte[] {
            0xAD, 0x00, 0x9F,
            0x8D, 0x0E, 0x9F,
            0xAD, 0x07, 0x9F }, Code(result));
    }

    [TestMethod]
    public async Task Machine_EveryFlatRegisterHasTheSameAddress()
    {
        var result = await Compile(@"
            stp");

        var names = result.State.Globals.GetChildVariables("App").ToDictionary(i => i.Name, i => i.Value);

        foreach (var (name, variable) in names.Where(i => i.Key.StartsWith("App:VERA:")))
        {
            var flat = "App:" + name["App:VERA:".Length..];
            Assert.AreEqual(names[flat].Value, variable.Value, name);
        }

        foreach (var (name, variable) in names.Where(i => i.Key.StartsWith("App:VIA1:")))
        {
            var flat = "App:V_" + name["App:VIA1:".Length..];
            Assert.AreEqual(names[flat].Value, variable.Value, name);
        }

        Assert.IsTrue(((AsmVariable)names["App:VERA"]).HideInVariables);
        Assert.IsTrue(((AsmVariable)names["App:VERA:CTRL"]).HideInVariables);
    }

    [TestMethod]
    public async Task Machine_TypeUsableForOwnInstance()
    {
        var result = await Compile(@"
            .constvar VeraRegisters other = $9F40
            lda other:CTRL");

        CollectionAssert.AreEqual(new byte[] { 0xAD, 0x45, 0x9F }, Code(result));
    }

    // Existing code keeps working: the flat names are unchanged, and the code's own names hide the machine's.
    [TestMethod]
    public async Task Machine_FlatNamesUnchanged()
    {
        var result = await Compile(@"
            lda DATA0
            sta CTRL
            lda V_PRB
            lda #DC_SEL_2");

        CollectionAssert.AreEqual(new byte[] { 0xAD, 0x23, 0x9F, 0x8D, 0x25, 0x9F, 0xAD, 0x00, 0x9F, 0xA9, 0x04 }, Code(result));
    }

    [TestMethod]
    public async Task Machine_OwnConstNamedVera()
    {
        var result = await Compile(@"
        .const VERA = $9F20
            lda VERA
            lda #<VERA");

        CollectionAssert.AreEqual(new byte[] { 0xAD, 0x20, 0x9F, 0xA9, 0x20 }, Code(result));
    }

    [TestMethod]
    public async Task Machine_OwnProcNamedVera()
    {
        var result = await Compile(@"
            jsr VERA
            lda VERA:CTRL
            stp
        .proc VERA
        .const CTRL = $1234
            rts
        .endproc");

        // jsr to the proc, and VERA:CTRL is the proc's constant, not the register
        CollectionAssert.AreEqual(new byte[] { 0x20, 0x17, 0x08, 0xAD, 0x34, 0x12 }, Code(result)[..6]);
    }

    [TestMethod]
    public async Task Machine_OwnLabelNamedVia1_ForwardReference()
    {
        var result = await Compile(@"
            jmp VIA1
            stp
        .VIA1:
            lda VIA1:PRB");

        // the label, defined after it's used, not the VIA at $9F00; VIA1:PRB is still the register
        CollectionAssert.AreEqual(new byte[] { 0x4C, 0x14, 0x08, 0xDB, 0xAD, 0x00, 0x9F }, Code(result));
    }

    [TestMethod]
    public async Task Machine_OwnStructNamedVera()
    {
        var result = await Compile(@"
        .struct VeraRegisters
            .padvar byte a
            .padvar byte b
        .endstruct
            .constvar VeraRegisters VERA = $1000
            lda VERA:b");

        CollectionAssert.AreEqual(new byte[] { 0xAD, 0x01, 0x10 }, Code(result));
    }

    [TestMethod]
    public async Task Machine_YmRegisters()
    {
        var result = await Compile(@"
            lda #$08
            sta YM:ADDRESS
            stz YM:DATA");

        CollectionAssert.AreEqual(new byte[] { 0xA9, 0x08, 0x8D, 0x40, 0x9F, 0x9C, 0x41, 0x9F }, Code(result));
    }

    [TestMethod]
    public async Task Machine_KernalRegisters_ZeroPage()
    {
        var result = await Compile(@"
            lda KERNAL:r0L
            sta KERNAL:r0H
            lda KERNAL:r15H
            lda (KERNAL:r1),y
            ldx #<KERNAL:r2");

        CollectionAssert.AreEqual(new byte[] {
            0xA5, 0x02,
            0x85, 0x03,
            0xA5, 0x21,
            0xB1, 0x04,
            0xA2, 0x06 }, Code(result));

        Assert.AreEqual(VariableDataType.Ushort, Find(result, "App:KERNAL:r0").VariableDataType);
    }

    // a wildcard that found the code's own name before still does, though VERA:CTRL now matches it too
    [TestMethod]
    public async Task Machine_WildcardStillFindsOwnName()
    {
        var result = await Compile(@"
        .scope lib
        .const CTRL = $1234
        .endscope
            lda App::CTRL");

        CollectionAssert.AreEqual(new byte[] { 0xAD, 0x34, 0x12 }, Code(result));
    }

    // a sign then a number is a number, not a relative label: -1, -$10, +2, -(1 + 1)
    [TestMethod]
    public async Task NegativeNumbers()
    {
        var result = await Compile(@"
        .struct Move
            .padvar sbyte dx
            .padvar sbyte dy
            .padvar sbyte dz
            .padvar sbyte dw
        .endstruct
            .var Move m = -1, -$10, +2, -(1 + 1)
            .byte -1
            .var sbyte s = -3");

        CollectionAssert.AreEqual(new byte[] { 0xFF, 0xF0, 0x02, 0xFE, 0xFF, 0xFD }, Code(result));
    }

    // relative labels still work
    [TestMethod]
    public async Task RelativeLabelsUnchanged()
    {
        var result = await Compile(@"
        .:  dex
            bne -
            beq +
            nop
        .:  stp");

        CollectionAssert.AreEqual(new byte[] { 0xCA, 0xD0, 0xFD, 0xF0, 0x01, 0xEA, 0xDB }, Code(result));
    }

    // ---------------------------------------------------------------------------------------
    // .vramvar

    private const string SpriteAttr = /*lang=bmasm*/ @"
        .struct SpriteAttr
            .padvar ushort address
            .padvar ushort x
            .padvar ushort y
            .padvar byte   flags
            .padvar byte   size
        .endstruct
";

    [TestMethod]
    public async Task Vramvar_NamesAndAddresses()
    {
        var result = await Compile(SpriteAttr + @"
            .vramvar SpriteAttr[128] sprites = $1FC00
            .vramvar byte[4096] tiles = $0000
            stp");

        Assert.AreEqual(0x1FC00, Value(result, "App:Main:sprites"));
        Assert.AreEqual(0x1FC02, Value(result, "App:Main:sprites:x"));

        var sprites = (AsmVariable)Find(result, "App:Main:sprites");
        Assert.IsTrue(sprites.Vram);
        Assert.IsFalse(sprites.HideInVariables);
        Assert.IsTrue(((AsmVariable)Find(result, "App:Main:sprites:x")).Vram);
        Assert.IsTrue(((AsmVariable)Find(result, "App:Main:tiles")).Vram);

        // nothing reserved
        CollectionAssert.AreEqual(new byte[] { 0xDB }, Code(result));
    }

    [TestMethod]
    public async Task Vramvar_AddressInExpressions()
    {
        var result = await Compile(SpriteAttr + @"
            .vramvar SpriteAttr[128] sprites = $1FC00
            lda #<(sprites:x + SpriteAttr:structsize * 3)
            sta VERA:ADDRx_L
            lda #>(sprites:x + SpriteAttr:structsize * 3)
            sta VERA:ADDRx_M
            lda #((sprites >> 16) | $10)
            sta VERA:ADDRx_H");

        CollectionAssert.AreEqual(new byte[] {
            0xA9, 0x1A, 0x8D, 0x20, 0x9F,
            0xA9, 0xFC, 0x8D, 0x21, 0x9F,
            0xA9, 0x11, 0x8D, 0x22, 0x9F }, Code(result));
    }

    [TestMethod]
    public async Task Vramvar_NotUsableAsACpuAddress()
    {
        StringAssert.Contains(await CompileFails(SpriteAttr + @"
            .vramvar SpriteAttr sprite = $1FC00
            lda sprite:x"), "is in VRAM");

        StringAssert.Contains(await CompileFails(@"
            .vramvar byte[16] tiles = $0000
            sta tiles,x"), "is in VRAM");
    }

    [TestMethod]
    public async Task Vramvar_NeedsAnAddress()
    {
        StringAssert.Contains(await CompileFails(@"
            .vramvar byte tile"), "needs the address in VRAM");
    }

    [TestMethod]
    public async Task Vramvar_NotANameForACpuAddress()
    {
        var result = await Compile(@"
            .vramvar byte[16] tiles = $0810
            stp");

        Assert.IsFalse(result.State.Procedure.Variables.TryGetValue(0x810, null!, out var v) && v is AsmVariable { Vram: true });
    }

    [TestMethod]
    public async Task Offsets_NotNamesForAnAddress()
    {
        var result = await Compile(Sprite + @"
            stp");

        // Sprite:frame is 4, but $04 isn't 'Sprite:frame'; nor is $05 VeraRegisters:CTRL
        var main = result.State.Procedure.Variables;
        Assert.IsFalse(main.TryGetValue(5, null!, out var five) && five is AsmVariable { StructOffset: true });
        Assert.IsFalse(main.TryGetValue(9, null!, out var nine) && nine is AsmVariable { StructOffset: true });
    }
}
