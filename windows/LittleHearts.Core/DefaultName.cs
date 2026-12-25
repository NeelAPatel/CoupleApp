using System.Globalization;
using System.Text;

namespace LittleHearts.Core;

public static class DefaultName
{
    public static string ForWindows(string buildSuffix, string fullName, string userName)
    {
        const string prefix = " (worktree: ";
        var raw = buildSuffix.StartsWith(prefix, StringComparison.Ordinal) && buildSuffix.EndsWith(')')
            ? "Win@" + buildSuffix[prefix.Length..^1]
            : FirstName(fullName) ?? userName;
        var filtered = string.Concat(raw.Where(c => !char.IsControl(c)));
        var result = "";
        var elements = StringInfo.GetTextElementEnumerator(filtered);
        while (elements.MoveNext())
        {
            var candidate = result + elements.GetTextElement();
            if (!Crypto.NameWithinLimits(candidate))
                break;
            result = candidate;
        }
        return Crypto.NormalizeName(result) ?? "Windows";
    }

    private static string? FirstName(string fullName) =>
        fullName.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
}
