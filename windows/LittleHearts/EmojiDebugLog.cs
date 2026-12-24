using System.Diagnostics;

namespace LittleHearts;

internal static class EmojiDebugLog
{
    private static string? path;

    public static void Configure(string profileDirectory) => path = Path.Combine(profileDirectory, "emoji-debug.log");

    [Conditional("DEBUG")]
    public static void Write(string message)
    {
        Debug.WriteLine(message);
        try { File.AppendAllText(path!, $"{DateTimeOffset.Now:O} {message}{Environment.NewLine}"); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
