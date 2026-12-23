using LittleHearts.Core;

namespace LittleHearts.Views;

public sealed class SettingsPageContext(CoupleClient client, string logPath, string profile, Action openAvatarPicker)
{
    public CoupleClient Client { get; } = client;
    public string LogPath { get; } = logPath;
    public string Profile { get; } = profile;
    public void OpenAvatarPicker() => openAvatarPicker();
}
