using System.Globalization;
using System.Text;

namespace LittleHearts.Core;

public static class TextLimits
{
    public static int Count(string text) => new StringInfo(text).LengthInTextElements;

    public static bool IsValid(string text) =>
        Count(text) is >= 1 and <= 150 && Encoding.UTF8.GetByteCount(text) <= 2000;
}
