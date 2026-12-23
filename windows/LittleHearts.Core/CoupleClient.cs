using System.Security.Cryptography;
using System.Text.Json;

namespace LittleHearts.Core;

public enum ClientState { Unpaired, Creating, Joining, Comparing, Paired, UnlinkPending }
public sealed class CoupleClient : IAsyncDisposable
{
    private readonly IClientStorage storage;
    private readonly RelayConnection connection;
    private readonly SemaphoreSlim gate = new(1,1);
    private ClientData data = new();
    private CancellationTokenSource? expiry;
    public ClientState State { get; private set; }
    public bool Online { get; private set; }
    public bool PartnerOnline { get; private set; }
    public string? Code { get; private set; }
    public long? ExpiresAt { get; private set; }
    public string[] Emoji { get; private set; } = [];
    public string? Error { get; private set; }
    public StoredMessage? Received => data.Received;
    public OutgoingMessage? Outgoing => data.Outgoing;
    public event Action? Changed;
    public CoupleClient(Uri url, IClientStorage storage) { this.storage = storage; connection = new(url); connection.Connected += OnConnected; connection.Received += OnFrame; connection.Disconnected += OnDisconnected; }
    public async Task StartAsync() { data = await storage.LoadAsync() ?? new(); State = data.UnlinkPending ? ClientState.UnlinkPending : data.Token is not null && data.PrivateKey is not null ? ClientState.Paired : ClientState.Unpaired; connection.Start(); Notify(); }
    private void Notify() => Changed?.Invoke();
    private Task Send(Frame frame) => connection.SendAsync(frame.Encode());
    private Task Save() => storage.SaveAsync(data);
    private async Task SendPending(Frame frame) { try { await Send(frame); } catch (Exception e) when (e is System.Net.WebSockets.WebSocketException or IOException or ObjectDisposedException) { connection.Reconnect(); } }
    private async Task Locked(Func<Task> action) { await gate.WaitAsync(); try { await action(); } finally { gate.Release(); } }
    private static byte[] B(string value) => Convert.FromBase64String(value);
    private byte[] Key() { var a = B(data.Creator ? data.PublicKey! : data.PartnerKey!); var b = B(data.Creator ? data.PartnerKey! : data.PublicKey!); return Crypto.Key(Crypto.Shared(B(data.PrivateKey!), B(data.PublicKey!), B(data.PartnerKey!)), a,b); }
    private void SetEmoji() { Emoji = Crypto.CheckEmoji(B(data.Creator ? data.PublicKey! : data.PartnerKey!), B(data.Creator ? data.PartnerKey! : data.PublicKey!)); State = ClientState.Comparing; }
    public Task CreateAsync() => Locked(async () => { if (!connection.IsConnected || State is not (ClientState.Unpaired or ClientState.Creating)) throw new InvalidOperationException(); var keys = Crypto.GenerateKeys(); data = new() { PrivateKey = keys.PrivateKey, PublicKey = keys.PublicKey, Token = Crypto.Token(), Creator = true }; State = ClientState.Creating; Error = null; Code = null; await Send(new() { Type = "pair.create", V = 1, Token = data.Token, Commitment = Convert.ToBase64String(Crypto.Commitment(B(data.PublicKey))) }); Notify(); });
    public Task JoinAsync(string code) => Locked(async () => { if (!connection.IsConnected || State != ClientState.Unpaired) throw new InvalidOperationException(); var keys = Crypto.GenerateKeys(); data = new() { PrivateKey = keys.PrivateKey, PublicKey = keys.PublicKey, Token = Crypto.Token() }; State = ClientState.Joining; Error = null; await Send(new() { Type = "pair.join", V = 1, Token = data.Token, PublicKey = data.PublicKey, Code = code }); Notify(); });
    public Task ConfirmAsync() => Locked(async () => { if (State != ClientState.Comparing) throw new InvalidOperationException(); data = data with { Confirmed = true }; await Save(); await Send(new() { Type = "pair.confirm" }); Notify(); });
    public Task CancelAsync() => Locked(async () => { if (State is ClientState.Creating or ClientState.Joining or ClientState.Comparing) { await Send(new() { Type = "pair.cancel" }); await Reset(); Notify(); } });
    public Task SendMessageAsync(string text) => Locked(async () => { if (State != ClientState.Paired) throw new InvalidOperationException(); var id = Guid.NewGuid().ToString(); var box = Crypto.Seal(Key(), B(data.PublicKey!), id, new(text, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())); data = data with { Outgoing = new(id, box) }; await Save(); if (Online) await SendPending(new() { Type = "send", Id = id, Box = box }); Notify(); });
    public Task ClearAsync() => Locked(async () => { data = data with { Received = null }; await Save(); Notify(); });
    public Task UnlinkAsync() => Locked(async () => { if (State != ClientState.Paired) throw new InvalidOperationException(); data = new() { Token = data.Token, UnlinkPending = true }; State = ClientState.UnlinkPending; await Save(); if (Online) await SendPending(new() { Type = "unlink" }); Notify(); });
    private async Task Reset() { expiry?.Cancel(); data = new(); State = ClientState.Unpaired; Code = null; ExpiresAt = null; Emoji = []; PartnerOnline = false; await Save(); }
    private Task OnConnected() => Locked(async () => { Error = null; Online = data.Token is null; if (data.Token is not null && (data.Confirmed || data.UnlinkPending)) await Send(new() { Type = "hello", V = 1, Token = data.Token }); Notify(); });
    private Task OnDisconnected(int? code) => Locked(async () => { Online = false; PartnerOnline = false; if (State is ClientState.Creating or ClientState.Joining or ClientState.Comparing && !data.Confirmed) await Reset(); if (code == 4000) Error = "replaced"; Notify(); });
    private Task OnFrame(string json) => Locked(async () =>
    {
        Frame? f; try { f = Frame.Decode(json); } catch (JsonException) { return; } if (f is null) return;
        switch (f.Type)
        {
            case "pair.code" when State == ClientState.Creating:
                Code = f.Code; ExpiresAt = f.ExpiresAt; expiry?.Cancel(); expiry = new(); var ct = expiry.Token; var wait = Math.Max(0, (f.ExpiresAt ?? 0) - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()); _ = Task.Run(async () => { try { await Task.Delay(TimeSpan.FromMilliseconds(wait), ct); await CreateAsync(); } catch (Exception e) when (e is OperationCanceledException or InvalidOperationException or System.Net.WebSockets.WebSocketException) { } }); break;
            case "pair.joined" when State == ClientState.Creating && f.PublicKey is not null:
                expiry?.Cancel(); try { data = data with { PartnerKey = f.PublicKey }; _ = Key(); SetEmoji(); await Send(new() { Type = "pair.reveal", PublicKey = data.PublicKey }); } catch (Exception e) when (e is CryptographicException or FormatException or ArgumentException) { await Send(new() { Type = "pair.cancel" }); await Reset(); Error = "invalid_key"; } break;
            case "pair.revealed" when State == ClientState.Joining && f.PublicKey is not null && f.Commitment is not null:
                try { if (!CryptographicOperations.FixedTimeEquals(Crypto.Commitment(B(f.PublicKey)), B(f.Commitment))) throw new CryptographicException(); data = data with { PartnerKey = f.PublicKey }; _ = Key(); SetEmoji(); } catch (Exception e) when (e is CryptographicException or FormatException or ArgumentException) { await Send(new() { Type = "pair.cancel" }); await Reset(); Error = "commitment_mismatch"; } break;
            case "pair.done" when State == ClientState.Comparing && data.Confirmed: Error = null; State = ClientState.Paired; Online = true; await Save(); break;
            case "pair.failed": await Reset(); Error = f.Reason; break;
            case "ready": Error = null; Online = true; PartnerOnline = f.PartnerOnline == true; if (data.UnlinkPending) await Send(new() { Type = "unlink" }); else { State = ClientState.Paired; if (data.Outgoing is not null) await Send(new() { Type = "send", Id = data.Outgoing.Id, Box = data.Outgoing.Box }); } break;
            case "presence": PartnerOnline = f.PartnerOnline == true; break;
            case "message" when State == ClientState.Paired && f.Id is not null && f.Box is not null:
                try { var message = Crypto.Open(Key(), B(data.PartnerKey!), f.Id, f.Box); if (data.LastReceivedId != f.Id && (data.LastReceivedAt is null || message.SentAt >= data.LastReceivedAt)) { data = data with { Received = new(f.Id, message.Text, message.SentAt), LastReceivedId = f.Id, LastReceivedAt = message.SentAt }; await Save(); } } catch (Exception e) when (e is CryptographicException or FormatException or JsonException or ArgumentException) { } await Send(new() { Type = "ack", Id = f.Id }); break;
            case "sent" when data.Outgoing?.Id == f.Id: data = data with { Outgoing = null }; await Save(); break;
            case "unlinked": await Reset(); break;
            case "error": Error = f.Code; if (f.Code == "bad_request") connection.Reconnect(); else if (State is ClientState.Joining or ClientState.Creating) await Reset(); break;
        }
        Notify();
    });
    public async ValueTask DisposeAsync() { expiry?.Cancel(); await connection.DisposeAsync(); expiry?.Dispose(); gate.Dispose(); }
}


