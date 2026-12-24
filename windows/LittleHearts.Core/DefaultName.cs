using System.Globalization;
using System.Text;

namespace LittleHearts.Core;

public static class DefaultName
{
    public static string ForWindows(string buildSuffix, string hostname)
    {
        const string prefix = " (worktree: ";
        var raw = buildSuffix.StartsWith(prefix, StringComparison.Ordinal) && buildSuffix.EndsWith(')')
            ? "Win@" + buildSuffix[prefix.Length..^1]
            : hostname.Split('.')[0];
        var filtered = string.Concat(raw.Where(c => !char.IsControl(c)));
        var result = "";
        var elements = StringInfo.GetTextElementEnumerator(filtered);
        while (elements.MoveNext())
        {
            var candidate = result + elements.GetTextElement();
            if (!Crypto.NameWithinLimits(candidate)) break;
            result = candidate;
        }
        return Crypto.NormalizeName(result) ?? "Windows";
    }
}
