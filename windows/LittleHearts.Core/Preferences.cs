namespace LittleHearts.Core;

public enum AppTheme
{
    System, Light, Dark
}
public enum AppBackground
{
    Mica, Acrylic
}
public enum AutoClear
{
    Never, OneHour, EightHours, TwentyFourHours
}
public enum SendAnimationType
{
    Direct, Gravity, Basic
}
public enum SendAnimationSource
{
    TypedText, MessageBox
}
public enum SendStatus
{
    Sending, Sent, Held, Error
}
public sealed record PartnerProfile(string Name = "Partner", string? Avatar = null);
public sealed record AppSettings(AppTheme Theme = AppTheme.System, AutoClear AutoClear = AutoClear.Never, bool StartAtLogin = true, bool ShowInTaskbar = false, AppBackground Background = AppBackground.Mica, string Avatar = "", SendAnimationType SendAnimation = SendAnimationType.Direct, SendAnimationSource SendAnimationSource = SendAnimationSource.MessageBox, bool Notifications = true, bool HideMessage = false, bool HidePartnerName = false);
public sealed record SentMessage(string Id, string Text, long SentAt, SendStatus Status);

public static class MessageExpiry
{
    public static TimeSpan? Remaining(AutoClear setting, long receivedAt, long now)
    {
        var hours = setting switch
        {
            AutoClear.OneHour => 1,
            AutoClear.EightHours => 8,
            AutoClear.TwentyFourHours => 24,
            _ => 0
        };
        if (hours == 0)
            return null;
        var remaining = (double)receivedAt + TimeSpan.FromHours(hours).TotalMilliseconds - now;
        return TimeSpan.FromMilliseconds(Math.Clamp(remaining, 0, TimeSpan.FromHours(hours).TotalMilliseconds));
    }
}
