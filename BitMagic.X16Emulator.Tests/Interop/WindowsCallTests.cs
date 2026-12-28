using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BitMagic.X16Emulator.Tests.Interop;

// the Uart tests check it against the core, which passes six arguments
[TestClass]
public class WindowsCallTests
{
    [TestMethod]
    public void Call_PassesEveryArgument()
    {
        nint[] sent = [(nint)0x1111_2222_3333_4444, 2, -3, 4, (nint)0x5555_6666_7777_8888];
        nint[] arguments = [];
        var pointer = WindowsCall.GetPointer((a1, a2, a3, a4, a5, _) =>
        {
            arguments = [a1, a2, a3, a4, a5];
            return 0;
        }, out var keepAlive);

        WindowsCall.Call(pointer, sent[0], sent[1], sent[2], sent[3], sent[4]);

        GC.KeepAlive(keepAlive);
        CollectionAssert.AreEqual(sent, arguments);
    }
}
