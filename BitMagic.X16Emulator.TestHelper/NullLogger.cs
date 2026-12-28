using BitMagic.Common;

namespace BitMagic.X16Emulator.TestHelper;

public class NullLogger : IEmulatorLogger
{
    public void Log(string message)
    {
    }

    public void LogError(string message)
    {
    }

    public void LogError(string message, ISourceFile source, int lineNumber)
    {
    }

    public void LogLine(string message)
    {
    }
}
