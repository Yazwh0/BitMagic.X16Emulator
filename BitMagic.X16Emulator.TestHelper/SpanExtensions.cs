namespace BitMagic.X16Emulator.TestHelper;

public static class SpanExtensions
{
    public static Span<byte> Set(this Span<byte> span, IEnumerable<byte> toSet, int index = 0)
    {
        foreach (var i in toSet)
        {
            span[index++] = i;
        }

        return span;
    }
}
