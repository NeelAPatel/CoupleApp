using System.Text.Json;

namespace LittleHearts.Core;

public sealed record StoredMessage(string Id, string Text, long SentAt);
public sealed record OutgoingMessage(string Id, string Box);
public sealed record ClientData
{
    public string? PrivateKey
    {
        get; init;
    }
    public string? PublicKey
    {
        get; init;
    }
    public string? PartnerKey
    {
        get; init;
    }
    public string? Token
    {
        get; init;
    }
    public string? CancelToken
    {
        get; init;
    }
    public string? SupportId
    {
        get; init;
    }
    public string? PartnerAvatar
    {
        get; init;
    }
    public string? PartnerAvatarOverride
    {
        get; init;
    }
    public string? OwnName
    {
        get; init;
    }
    public long? PartnerProfileAt
    {
        get; init;
    }
    public string? PartnerName
    {
        get; init;
    }
    public bool AboutYouCompleted
    {
        get; init;
    }
    public bool Creator
    {
        get; init;
    }
    public bool Confirmed
    {
        get; init;
    }
    public bool PairingUnfinished
    {
        get; init;
    }
    public bool UnlinkPending
    {
        get; init;
    }
    public bool KeptForReinstall
    {
        get; init;
    }
    public StoredMessage? Received
    {
        get; init;
    }
    public string? LastReceivedId
    {
        get; init;
    }
    public long? LastReceivedAt
    {
        get; init;
    }
    public OutgoingMessage? Outgoing
    {
        get; init;
    }
    public PartnerProfile? Profile
    {
        get; init;
    }
    public AppSettings? Settings
    {
        get; init;
    }
    public SentMessage? LastSent
    {
        get; init;
    }
    public long? ReceivedAt
    {
        get; init;
    }
}
public interface IClientStorage
{
    Task<ClientData?> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(ClientData data, CancellationToken cancellationToken = default);
}
public interface IKeyCopyStorage
{
    Action<string>? Diagnostic
    {
        get; set;
    }
    Task DeleteKeyCopiesAsync(CancellationToken cancellationToken = default);
}
public sealed class AtomicFileStorage(string path, Func<byte[], byte[]> encrypt, Func<byte[], byte[]> decrypt) : IClientStorage, IKeyCopyStorage
{
    private string KeyPath => Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, "keys.dat");
    public Action<string>? Diagnostic
    {
        get; set;
    }
    private sealed record KeyCopy(string? PrivateKey, string? PublicKey, string? PartnerKey, string? Token, string? SupportId, bool Creator, bool Confirmed);
    private static bool Complete(ClientData d) => !string.IsNullOrEmpty(d.PrivateKey) && !string.IsNullOrEmpty(d.PublicKey) && !string.IsNullOrEmpty(d.PartnerKey) && !string.IsNullOrEmpty(d.Token) && d.Confirmed && !d.PairingUnfinished && !d.UnlinkPending;
    private static KeyCopy Keys(ClientData d) => new(d.PrivateKey, d.PublicKey, d.PartnerKey, d.Token, d.SupportId, d.Creator, d.Confirmed);
    private void Log(string message)
    {
        try
        {
            Diagnostic?.Invoke(message);
        }
        catch (Exception) { }
    }
    // Read without LoadAsync's recovery and cleanup side effects. Uncertainty must preserve data.
    public async Task<bool> MayHavePairingAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            foreach (var file in new[] { path + ".bad", KeyPath + ".bad" })
            {
                try
                {
                    File.GetAttributes(file);
                    return true;
                }
                catch (FileNotFoundException) { }
                catch (DirectoryNotFoundException) { }
            }
            var (data, bad) = await ReadAsync(path, false, cancellationToken, true);
            var (copy, copyBad) = await ReadAsync(KeyPath, true, cancellationToken);
            return bad || copyBad || copy is not null || (data is not null &&
                (!string.IsNullOrEmpty(data.Token) || data.Confirmed || data.PairingUnfinished || data.UnlinkPending ||
                 !string.IsNullOrEmpty(data.PrivateKey) || !string.IsNullOrEmpty(data.PublicKey) || !string.IsNullOrEmpty(data.PartnerKey)));
        }
        catch (Exception) { return true; }
    }
    public async Task<ClientData?> LoadAsync(CancellationToken cancellationToken = default)
    {
        var (data, bad) = await ReadAsync(path, false, cancellationToken);
        if (data is not null && !bad)
        {
            if (Complete(data))
            {
                await WriteCopyAsync(data, cancellationToken);
            }
            else if (string.IsNullOrEmpty(data.Token) && !data.Confirmed && !data.PairingUnfinished && !data.UnlinkPending)
            {
                try
                {
                    await DeleteKeyCopiesAsync(cancellationToken);
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log("Key copy cleanup failed: " + e.GetType().Name); }
            }
            return data;
        }
        var (copy, copyBad) = await ReadAsync(KeyPath, true, cancellationToken);
        if (!copyBad && copy is not null && Complete(copy))
        {
            Log("State restored from local key copy");
            return copy;
        }
        return null;
    }
    private async Task<(ClientData? Data, bool Bad)> ReadAsync(string file, bool keyFile, CancellationToken cancellationToken, bool strictPairing = false)
    {
        byte[] bytes;
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                bytes = await File.ReadAllBytesAsync(file, cancellationToken);
                break;
            }
            catch (FileNotFoundException) { return (null, false); }
            catch (DirectoryNotFoundException) { return (null, false); }
            catch (Exception e) when ((e is IOException or UnauthorizedAccessException) && attempt < 2)
            {
                await Task.Delay(100, cancellationToken);
            }
        }
        try
        {
            using var document = JsonDocument.Parse(decrypt(bytes));
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                return (null, true);
            var result = new ClientData();
            var keyError = false;
            if (!keyFile)
                foreach (var name in new[] { nameof(ClientData.PrivateKey), nameof(ClientData.PublicKey), nameof(ClientData.PartnerKey), nameof(ClientData.Token), nameof(ClientData.Confirmed) })
                    if (!document.RootElement.TryGetProperty(name, out _))
                        keyError = true;
            foreach (var property in typeof(ClientData).GetProperties())
            {
                if (!document.RootElement.TryGetProperty(property.Name, out var value))
                    continue;
                try
                {
                    property.SetValue(result, property.Name == nameof(ClientData.Settings) ? ReadSettings(value) : value.Deserialize(property.PropertyType));
                }
                catch (Exception e) when (e is JsonException or NotSupportedException or ArgumentException)
                {
                    if (property.Name is nameof(ClientData.PrivateKey) or nameof(ClientData.PublicKey) or nameof(ClientData.PartnerKey) or nameof(ClientData.Token) or nameof(ClientData.Confirmed) ||
                        (strictPairing && property.Name is nameof(ClientData.PairingUnfinished) or nameof(ClientData.UnlinkPending)))
                        keyError = true;
                }
            }
            return (result, keyError || (keyFile && !Complete(result)) || (!keyFile && result.Confirmed && !result.PairingUnfinished && !result.UnlinkPending && !Complete(result)));
        }
        catch (Exception e) when (e is System.Security.Cryptography.CryptographicException or JsonException or FormatException or ArgumentException) { return (null, true); }
    }
    private static AppSettings? ReadSettings(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Object)
            return null;
        var values = JsonSerializer.SerializeToNode(new AppSettings())!.AsObject();
        foreach (var property in typeof(AppSettings).GetProperties())
        {
            if (!value.TryGetProperty(property.Name, out var item))
                continue;
            try
            {
                var parsed = item.Deserialize(property.PropertyType);
                if (parsed is null || (property.PropertyType.IsEnum && !Enum.IsDefined(property.PropertyType, parsed)))
                    continue;
                values[property.Name] = JsonSerializer.SerializeToNode(parsed, property.PropertyType);
            }
            catch (Exception e) when (e is JsonException or NotSupportedException or ArgumentException) { }
        }
        return values.Deserialize<AppSettings>();
    }
    public async Task SaveAsync(ClientData data, CancellationToken cancellationToken = default)
    {
        var (_, bad) = await ReadAsync(path, false, cancellationToken);
        if (bad)
            await ReadAsync(KeyPath, true, cancellationToken); // a locked copy: discard nothing
        if (bad)
            File.Move(path, path + ".bad", true);
        await WriteAsync(path, JsonSerializer.SerializeToUtf8Bytes(data), cancellationToken);
        if (Complete(data))
            await WriteCopyAsync(data, cancellationToken);
    }
    private async Task WriteCopyAsync(ClientData data, CancellationToken cancellationToken)
    {
        var stale = false;
        try
        {
            var (old, bad) = await ReadAsync(KeyPath, true, cancellationToken);
            if (!bad && old is not null && Keys(old) == Keys(data))
                return;
            stale = old is not null && !bad && Keys(old) != Keys(data);
            if (bad)
                File.Move(KeyPath, KeyPath + ".bad", true);
            await WriteAsync(KeyPath, JsonSerializer.SerializeToUtf8Bytes(Keys(data)), cancellationToken);
        }
        catch (Exception e) when (e is not OperationCanceledException) { Log("Key copy write failed: " + e.GetType().Name); try { if (stale) File.Delete(KeyPath); } catch (Exception deleteError) when (deleteError is IOException or UnauthorizedAccessException) { Log("Stale key copy removal failed: " + deleteError.GetType().Name); } }
    }
    public async Task DeleteKeyCopiesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var file in new[] { KeyPath, KeyPath + ".bad", path + ".bad" })
        {
            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    using var stream = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                    break;
                }
                catch (FileNotFoundException) { break; }
                catch (DirectoryNotFoundException) { break; }
                catch (Exception e) when ((e is IOException or UnauthorizedAccessException) && attempt < 2) { await Task.Delay(100, cancellationToken); }
            }
        }
        File.Delete(KeyPath);
        File.Delete(KeyPath + ".bad");
        File.Delete(path + ".bad");
    }
    private async Task WriteAsync(string file, byte[] bytes, CancellationToken cancellationToken)
    {
        var full = Path.GetFullPath(file);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        var temp = full + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.Asynchronous))
            {
                await stream.WriteAsync(encrypt(bytes), cancellationToken);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temp, full, true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
