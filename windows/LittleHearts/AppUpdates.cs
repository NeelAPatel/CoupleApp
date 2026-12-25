using LittleHearts.Core;
using System.Diagnostics;
using System.Reflection;

namespace LittleHearts;

internal sealed class AppUpdates
{
    private readonly HttpClient http = new(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromMinutes(10) };
    private readonly SignedUpdateClient client;
    private readonly string root;
    private readonly string logPath;

    private AppUpdates(string feed, string key, string logPath)
    {
#if LITTLEHEARTS_UPDATE_TRIAL
        const bool allowLoopback = true;
#else
        const bool allowLoopback = false;
#endif
        client = new SignedUpdateClient(new Uri(feed), key, http, allowLoopback);
        root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), WindowsBuildIdentity.Current.DataRoot);
        this.logPath = logPath;
    }

    public static AppUpdates? Create(string logPath)
    {
        var metadata = typeof(App).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>();
        var feed = metadata.FirstOrDefault(x => x.Key == "UpdateFeed")?.Value;
        var key = metadata.FirstOrDefault(x => x.Key == "UpdatePublicKey")?.Value;
        if (string.IsNullOrWhiteSpace(feed) || string.IsNullOrWhiteSpace(key))
            return null;
        try
        {
            return new AppUpdates(feed, key, logPath);
        }
        catch
        {
            try
            {
                File.AppendAllText(logPath, $"{DateTimeOffset.UtcNow:O} update configuration-failed{Environment.NewLine}");
            }
            catch (Exception) { }
            throw;
        }
    }

    private void Log(string outcome)
    {
        try
        {
            File.AppendAllText(logPath, $"{DateTimeOffset.UtcNow:O} update {outcome}{Environment.NewLine}");
        }
        catch (Exception) { }
    }

    public async Task<UpdateManifest?> CheckAsync()
    {
        try
        {
            var update = await client.CheckAsync(typeof(App).Assembly.GetName().Version!);
            Log(update is null ? "up-to-date" : "available");
            return update;
        }
        catch { Log("check-failed"); throw; }
    }

    public async Task InstallAsync(UpdateManifest update)
    {
        try
        {
            using var file = await client.DownloadAsync(update, root);
            using var process = Process.Start(new ProcessStartInfo(file.Name, "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /RELAUNCH") { UseShellExecute = true });
            if (process is null)
                throw new InvalidOperationException("Installer did not start.");
            Log("installer-started");
        }
        catch { Log("install-failed"); throw; }
    }
}
