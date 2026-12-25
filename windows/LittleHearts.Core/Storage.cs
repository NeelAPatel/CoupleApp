using System.Text.Json;

namespace LittleHearts.Core;

public sealed record StoredMessage(string Id, string Text, long SentAt);
public sealed record OutgoingMessage(string Id, string Box);
public sealed record ClientData
{
    public string? PrivateKey { get; init; }
    public string? PublicKey { get; init; }
    public string? PartnerKey { get; init; }
    public string? Token { get; init; }
    public string? CancelToken { get; init; }
    public string? SupportId { get; init; }
    public string? PartnerAvatar { get; init; }
    public string? PartnerAvatarOverride { get; init; }
    public string? OwnName { get; init; }
    public long? PartnerProfileAt { get; init; }
    public string? PartnerName { get; init; }
    public bool AboutYouCompleted { get; init; }
    public bool Creator { get; init; }
    public bool Confirmed { get; init; }
    public bool PairingUnfinished { get; init; }
    public bool UnlinkPending { get; init; }
    public bool KeptForReinstall { get; init; }
    public StoredMessage? Received { get; init; }
    public string? LastReceivedId { get; init; }
    public long? LastReceivedAt { get; init; }
    public OutgoingMessage? Outgoing { get; init; }
    public PartnerProfile? Profile { get; init; }
    public AppSettings? Settings { get; init; }
    public SentMessage? LastSent { get; init; }
    public long? ReceivedAt { get; init; }
}
public interface IClientStorage
{
    Task<ClientData?> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(ClientData data, CancellationToken cancellationToken = default);
}
public sealed class AtomicFileStorage(string path, Func<byte[], byte[]> encrypt, Func<byte[], byte[]> decrypt) : IClientStorage
{
    public async Task<ClientData?> LoadAsync(CancellationToken cancellationToken = default)
    {
        byte[] bytes;
        for (var attempt = 0; ; attempt++)
        {
            try { bytes = await File.ReadAllBytesAsync(path, cancellationToken); break; }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
            catch (Exception e) when ((e is IOException or UnauthorizedAccessException) && attempt < 2)
            {
                await Task.Delay(100, cancellationToken);
            }
        }
        try
        {
            using var document = JsonDocument.Parse(decrypt(bytes));
            if (document.RootElement.ValueKind != JsonValueKind.Object) return null;
            var result = new ClientData();
            foreach (var property in typeof(ClientData).GetProperties())
            {
                if (!document.RootElement.TryGetProperty(property.Name, out var value)) continue;
                try { property.SetValue(result, property.Name == nameof(ClientData.Settings) ? ReadSettings(value) : value.Deserialize(property.PropertyType)); }
                catch (Exception e) when (e is JsonException or NotSupportedException or ArgumentException) { }
            }
            return result;
        }
        catch (Exception e) when (e is System.Security.Cryptography.CryptographicException or JsonException or FormatException or ArgumentException) { return null; }
    }
    private static AppSettings? ReadSettings(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Object) return null;
        var values = JsonSerializer.SerializeToNode(new AppSettings())!.AsObject();
        foreach (var property in typeof(AppSettings).GetProperties())
        {
            if (!value.TryGetProperty(property.Name, out var item)) continue;
            try
            {
                var parsed = item.Deserialize(property.PropertyType);
                if (parsed is null || (property.PropertyType.IsEnum && !Enum.IsDefined(property.PropertyType, parsed))) continue;
                values[property.Name] = JsonSerializer.SerializeToNode(parsed, property.PropertyType);
            }
            catch (Exception e) when (e is JsonException or NotSupportedException or ArgumentException) { }
        }
        return values.Deserialize<AppSettings>();
    }
    public async Task SaveAsync(ClientData data, CancellationToken cancellationToken = default)
    {
        var full = Path.GetFullPath(path); Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        var temp = full + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try { await File.WriteAllBytesAsync(temp, encrypt(JsonSerializer.SerializeToUtf8Bytes(data)), cancellationToken); File.Move(temp, full, true); }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
