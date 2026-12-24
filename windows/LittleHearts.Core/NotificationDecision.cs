namespace LittleHearts.Core;

public sealed record NotificationContent(string Title, string Body, string? Avatar);

public static class NotificationDecision
{
    public static NotificationContent? Decide(AppSettings settings, bool panelOpen, bool alreadySeen, string name, string message, string? avatar, bool isTest = false)
    {
        if (!settings.Notifications || (!isTest && (panelOpen || alreadySeen))) return null;
        return new(settings.HidePartnerName ? "Your partner" : name,
            settings.HideMessage ? "wants to say something!" : message,
            settings.HidePartnerName || string.IsNullOrWhiteSpace(avatar) ? null : avatar);
    }
}
