using LittleHearts.Core;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Text;
using Microsoft.UI.Dispatching;
using Microsoft.Win32;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;

namespace LittleHearts;

// All toast and rendering work runs on the panel's dispatcher. Client events may come from any thread.
public sealed class NotificationService : IDisposable
{
    private readonly CoupleClient client;
    private readonly PanelWindow panel;
    private readonly DispatcherQueue dispatcher;
    private readonly string directory;
    private readonly string logPath;
    private readonly string aumid;
    private readonly HashSet<string> seen = new();
    private ToastNotifier? notifier;
    private ToastNotification? shown;
    private bool initialized;
    private bool disposed;
    private string? previousId;
    private AppSettings? previousSettings;
    private string? shownAvatar;
    private int generation;

    public NotificationService(CoupleClient client, PanelWindow panel, string profile, string directory, string logPath)
    {
        this.client = client;
        this.panel = panel;
        this.directory = directory;
        this.logPath = logPath;
        aumid = WindowsBuildIdentity.Current.NotificationId(profile);
        dispatcher = panel.DispatcherQueue;
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey($@"Software\Classes\AppUserModelId\{aumid}");
            key.SetValue("DisplayName", WindowsBuildIdentity.Current.DisplayName);
            key.SetValue("IconUri", Path.Combine(AppContext.BaseDirectory, "windows-256.png"));
            notifier = ToastNotificationManager.CreateToastNotifier(aumid);
        }
        catch (Exception ex) { LogFailure(ex); }
        panel.PanelOpening += Remove;
        client.Changed += OnClientChanged;
    }

    private void OnClientChanged()
    {
        try
        {
            var message = client.Received;
            var settings = client.Settings;
            var state = client.State;
            var profile = client.Profile;
            dispatcher.TryEnqueue(() => ProcessChange(message, settings, state, profile));
        }
        catch (Exception ex) { LogFailure(ex); }
    }

    private void ProcessChange(StoredMessage? message, AppSettings settings, ClientState state, PartnerProfile profile)
    {
        try
        {
            if (disposed)
                return;
            if (!initialized)
            {
                initialized = true;
                if (state != ClientState.Paired)
                {
                    Remove();
                    try
                    {
                        foreach (var path in Directory.EnumerateFiles(directory, "notification-avatar-*.png"))
                            DeleteAvatar(path);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                }
                previousId = message?.Id;
                previousSettings = settings;
                if (message is not null)
                    seen.Add(message.Id);
                return;
            }
            if (!settings.Notifications || state != ClientState.Paired || (previousId is not null && message is null)
                || (previousSettings is not null && (previousSettings.HideMessage != settings.HideMessage || previousSettings.HidePartnerName != settings.HidePartnerName)))
                Remove();
            previousSettings = settings;
            previousId = message?.Id;
            if (message is null || state != ClientState.Paired)
                return;
            var alreadySeen = !seen.Add(message.Id);
            var content = NotificationDecision.Decide(settings, panel.IsPanelOpen, alreadySeen, profile.Name, message.Text, profile.Avatar);
            if (content is not null)
                _ = ShowAsync(content);
        }
        catch (Exception ex) { LogFailure(ex); }
    }

    public void ShowTest()
    {
        try
        {
            var profile = client.Profile;
            var content = NotificationDecision.Decide(client.Settings, panel.IsPanelOpen, false, profile.Name, "This is a test notification", profile.Avatar, isTest: true);
            if (content is not null)
                _ = ShowAsync(content);
        }
        catch (Exception ex) { LogFailure(ex); }
    }

    public bool IsWindowsDisabled()
    {
        try
        {
            return notifier is not null && notifier.Setting != NotificationSetting.Enabled;
        }
        catch (Exception ex) { LogFailure(ex); return false; }
    }

    private async Task ShowAsync(NotificationContent content)
    {
        try
        {
            Remove();
            var current = generation;
            string? avatarPath = null;
            if (content.Avatar is not null)
            {
                try
                {
                    avatarPath = !AvatarEmoji.CanDisplay(content.Avatar) ? Path.Combine(AppContext.BaseDirectory, "windows-256.png") : await RenderAvatarAsync(content.Avatar);
                }
                catch (Exception ex) { LogFailure(ex); }
            }
            if (disposed || current != generation || notifier is null)
            {
                DeleteAvatar(avatarPath);
                return;
            }
            shownAvatar = avatarPath;
            var xml = new XmlDocument();
            var toast = xml.CreateElement("toast");
            xml.AppendChild(toast);
            var visual = xml.CreateElement("visual");
            toast.AppendChild(visual);
            var binding = xml.CreateElement("binding");
            binding.SetAttribute("template", "ToastGeneric");
            visual.AppendChild(binding);
            foreach (var value in new[] { content.Title, content.Body })
            {
                var text = xml.CreateElement("text");
                text.AppendChild(xml.CreateTextNode(value));
                binding.AppendChild(text);
            }
            if (avatarPath is not null)
            {
                var image = xml.CreateElement("image");
                image.SetAttribute("placement", "appLogoOverride");
                image.SetAttribute("hint-crop", "circle");
                image.SetAttribute("src", new Uri(avatarPath).AbsoluteUri);
                binding.AppendChild(image);
            }
            var notification = new ToastNotification(xml) { Tag = "message" };
            notification.Activated += OnActivated;
            shown = notification;
            notifier.Show(notification);
        }
        catch (Exception ex) { LogFailure(ex); Remove(); }
    }

    private async Task<string> RenderAvatarAsync(string avatar)
    {
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, $"notification-avatar-{Guid.NewGuid():N}.png");
        var device = CanvasDevice.GetSharedDevice();
        using var target = new CanvasRenderTarget(device, 128, 128, 96);
        using (var drawing = target.CreateDrawingSession())
        using (var format = new CanvasTextFormat { FontFamily = "Segoe UI Emoji", FontSize = 100, HorizontalAlignment = CanvasHorizontalAlignment.Center, VerticalAlignment = CanvasVerticalAlignment.Center, Options = CanvasDrawTextOptions.EnableColorFont })
        {
            drawing.Clear(Microsoft.UI.Colors.Transparent);
            drawing.DrawText(avatar, new Windows.Foundation.Rect(0, 0, 128, 128), Microsoft.UI.Colors.White, format);
        }
        await target.SaveAsync(path, CanvasBitmapFileFormat.Png);
        return path;
    }

    private void OnActivated(ToastNotification sender, object args)
    {
        try
        {
            dispatcher.TryEnqueue(() => { try { if (!disposed) panel.Open(); } catch (Exception ex) { LogFailure(ex); } });
        }
        catch (Exception ex) { LogFailure(ex); }
    }

    public void Remove()
    {
        generation++;
        var old = shown;
        shown = null;
        if (old is not null)
        {
            try
            {
                old.Activated -= OnActivated;
                notifier?.Hide(old);
            }
            catch (Exception ex) { LogFailure(ex); }
        }
        try
        {
            ToastNotificationManager.History.Clear(aumid);
        }
        catch (Exception ex) { LogFailure(ex); }
        DeleteAvatar(shownAvatar);
        shownAvatar = null;
    }

    private void DeleteAvatar(string? path)
    {
        try
        {
            if (path is not null && Path.GetFileName(path).StartsWith("notification-avatar-", StringComparison.Ordinal))
                File.Delete(path);
        }
        catch (Exception ex) { LogFailure(ex); }
    }

    public void LogFailure(Exception ex)
    {
        // Windows reports "element not found" until this app has shown its first notification.
        if (ex.HResult == unchecked((int)0x80070490))
            return;
        try
        {
            Directory.CreateDirectory(directory);
            File.AppendAllText(logPath, $"{DateTimeOffset.UtcNow:O} notification_exception {ex.GetType().Name} hresult=0x{ex.HResult:X8}{Environment.NewLine}");
        }
        catch (Exception) { }
    }

    public void Dispose()
    {
        try
        {
            disposed = true;
            client.Changed -= OnClientChanged;
            panel.PanelOpening -= Remove;
            Remove();
        }
        catch (Exception ex) { LogFailure(ex); }
    }
}


