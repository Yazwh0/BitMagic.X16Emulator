using BitMagic.Common;
using BitMagic.Compiler;
using BitMagic.Compiler.Files;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests;

// .struct / .endstruct, struct instances with .padvar, .var and .constvar, and their field names.
[TestClass]
public class Structs
{
    private const string Header = @"
            .machine CommanderX16R40
            .org $810
";

    private const string Sprite = @"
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

        Assert.AreEqual(9, Value(result, "App:Main:Sprite:size"));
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
            lda #Sprite:size * 2");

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
            lda enemies:frame + Sprite:size * 3");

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

        Assert.AreEqual(3, Value(result, "App:Main:Thing:size"));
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

        Assert.AreEqual(3, Value(result, "App:Main:Node:size"));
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

        Assert.AreEqual(2, Value(result, "App:Main:game:Point:size"));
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
    public async Task Error_FieldCalledSize()
    {
        StringAssert.Contains(await CompileFails(@"
        .struct Bad
            .padvar byte size
        .endstruct"), "'size'");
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
}
