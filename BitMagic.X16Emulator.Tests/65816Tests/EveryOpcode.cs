using System.Reflection;

namespace BitMagic.X16Emulator.Tests.Opcodes65816;

// A test that's for an opcode has it as its first parameter, and checks that's what it ran. So the rows of all of them should
// have every opcode.
[TestClass]
public class EveryOpcode
{
    [TestMethod]
    public void HasATest()
    {
        var tested = typeof(EveryOpcode).Assembly.GetTypes()
            .Where(i => i.Namespace == typeof(EveryOpcode).Namespace)
            .SelectMany(i => i.GetMethods())
            .Where(i => i.GetParameters().FirstOrDefault()?.Name == "opcode")
            .SelectMany(i => i.GetCustomAttributes<DataRowAttribute>())
            .Select(i => (int)i.Data[0]!)
            .ToHashSet();

        var missing = Enumerable.Range(0, 256).Where(i => !tested.Contains(i)).Select(i => $"${i:X2}");
        Assert.AreEqual("", string.Join(", ", missing));
    }
}
