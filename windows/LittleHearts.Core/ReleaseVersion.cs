namespace LittleHearts.Core;

public static class ReleaseVersion
{
    public static bool IsNewer(string? tag, Version current)
    {
        if (tag is null || !System.Text.RegularExpressions.Regex.IsMatch(tag, @"^v(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)$")
            || !Version.TryParse(tag[1..], out var latest))
            throw new FormatException("Invalid release tag.");
        return latest.CompareTo(new Version(current.Major, current.Minor, Math.Max(0, current.Build))) > 0;
    }
}
