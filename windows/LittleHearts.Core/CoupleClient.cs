using System.Security.Cryptography;
using System.Text.Json;

namespace LittleHearts.Core;

public enum ClientState
{
    Unpaired,
    Creating,
    Joining,
    Comparing,
    Paired,
    UnlinkPending
}

public sealed class CoupleClient : IAsyncDisposable
{
    private readonly IClientStorage storage;
    private readonly RelayConnection connection;
    private readonly NonBlockingClientLogger? logger;
    private readonly SemaphoreSlim gate = new(1, 1);
    private ClientData data = new();
    private CancellationTokenSource? expiry;

    public ClientState State { get; private set; }
    public bool Online { get; private set; }
    public bool PartnerOnline { get; private set; }
    public string? Code { get; private set; }
    public string? SupportId => data.SupportId;
    public long? ExpiresAt { get; private set; }
    public string[] Emoji { get; private set; } = [];
    public string? Error { get; private set; }
    public StoredMessage? Received => data.Received;
    public OutgoingMessage? Outgoing => data.Outgoing;
    public event Action? Changed;

    public CoupleClient(Uri url, IClientStorage storage, IClientLogger? logger = null)
    {
        this.storage = storage;
        this.logger = logger is null ? null : new(logger);
        connection = new(url);
        connection.Connected += OnConnected;
        connection.Received += OnFrame;
        connection.Disconnected += OnDisconnected;
        connection.Faulted += OnConnectionException;
    }

    public async Task StartAsync()
    {
        data = await storage.LoadAsync() ?? new();
        SetState(data.UnlinkPending
            ? ClientState.UnlinkPending
            : data.Token is not null && data.PrivateKey is not null
                ? ClientState.Paired
                : ClientState.Unpaired);
        connection.Start();
        Notify();
    }

    private void Notify() => Changed?.Invoke();

    private void Log(ClientLogEvent logEvent, string? value = null, int? closeCode = null)
    {
        logger?.Write(new(DateTimeOffset.UtcNow, logEvent, value, closeCode));
    }

    private void LogException(Exception exception)
    {
        Log(ClientLogEvent.Exception, exception.GetType().Name);
    }

    private void SetState(ClientState state)
    {
        if (State == state)
        {
            return;
        }

        State = state;
        Log(ClientLogEvent.StateChanged, state.ToString());
    }

    private async Task Send(Frame frame)
    {
        await connection.SendAsync(frame.Encode());
        if (frame.Type == "send")
        {
            LogMessageId(ClientLogEvent.MessageSent, frame.Id);
        }
        else if (frame.Type == "ack")
        {
            LogMessageId(ClientLogEvent.MessageAcknowledged, frame.Id);
        }
    }

    private void LogMessageId(ClientLogEvent logEvent, string? id)
    {
        if (Guid.TryParseExact(id, "D", out var parsed))
        {
            Log(logEvent, parsed.ToString("D"));
        }
    }

    private Task Save() => storage.SaveAsync(data);

    private async Task SendPending(Frame frame)
    {
        try
        {
            await Send(frame);
        }
        catch (Exception exception) when (exception is System.Net.WebSockets.WebSocketException or IOException or ObjectDisposedException)
        {
            LogException(exception);
            connection.Reconnect();
        }
    }

    private async Task Locked(Func<Task> action)
    {
        await gate.WaitAsync();
        try
        {
            await action();
        }
        finally
        {
            gate.Release();
        }
    }

    private static byte[] B(string value) => Convert.FromBase64String(value);

    private byte[] Key()
    {
        var a = B(data.Creator ? data.PublicKey! : data.PartnerKey!);
        var b = B(data.Creator ? data.PartnerKey! : data.PublicKey!);
        return Crypto.Key(Crypto.Shared(B(data.PrivateKey!), B(data.PublicKey!), B(data.PartnerKey!)), a, b);
    }

    private void SetEmoji()
    {
        Emoji = Crypto.CheckEmoji(
            B(data.Creator ? data.PublicKey! : data.PartnerKey!),
            B(data.Creator ? data.PartnerKey! : data.PublicKey!));
        SetState(ClientState.Comparing);
    }

    public Task CreateAsync() => Locked(async () =>
    {
        if (!connection.IsConnected || State is not (ClientState.Unpaired or ClientState.Creating))
        {
            throw new InvalidOperationException();
        }

        var keys = Crypto.GenerateKeys();
        data = new()
        {
            PrivateKey = keys.PrivateKey,
            PublicKey = keys.PublicKey,
            Token = Crypto.Token(),
            Creator = true
        };
        SetState(ClientState.Creating);
        Error = null;
        Code = null;
        await Send(new()
        {
            Type = "pair.create",
            V = 1,
            Token = data.Token,
            Commitment = Convert.ToBase64String(Crypto.Commitment(B(data.PublicKey)))
        });
        Notify();
    });

    public Task JoinAsync(string code) => Locked(async () =>
    {
        if (!connection.IsConnected || State != ClientState.Unpaired)
        {
            throw new InvalidOperationException();
        }

        var keys = Crypto.GenerateKeys();
        data = new()
        {
            PrivateKey = keys.PrivateKey,
            PublicKey = keys.PublicKey,
            Token = Crypto.Token()
        };
        SetState(ClientState.Joining);
        Error = null;
        await Send(new()
        {
            Type = "pair.join",
            V = 1,
            Token = data.Token,
            PublicKey = data.PublicKey,
            Code = code
        });
        Notify();
    });

    public Task ConfirmAsync() => Locked(async () =>
    {
        if (State != ClientState.Comparing)
        {
            throw new InvalidOperationException();
        }

        data = data with { Confirmed = true };
        await Save();
        await Send(new() { Type = "pair.confirm" });
        Notify();
    });

    public Task CancelAsync() => Locked(async () =>
    {
        if (State is ClientState.Creating or ClientState.Joining or ClientState.Comparing)
        {
            await Send(new() { Type = "pair.cancel" });
            await Reset();
            Notify();
        }
    });

    public Task SendMessageAsync(string text) => Locked(async () =>
    {
        if (State != ClientState.Paired)
        {
            throw new InvalidOperationException();
        }

        var id = Guid.NewGuid().ToString();
        var box = Crypto.Seal(Key(), B(data.PublicKey!), id, new(text, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));
        data = data with { Outgoing = new(id, box) };
        await Save();
        if (Online)
        {
            await SendPending(new() { Type = "send", Id = id, Box = box });
        }

        Notify();
    });

    public Task ClearAsync() => Locked(async () =>
    {
        data = data with { Received = null };
        await Save();
        Notify();
    });

    public Task UnlinkAsync() => Locked(async () =>
    {
        if (State != ClientState.Paired)
        {
            throw new InvalidOperationException();
        }

        data = new() { Token = data.Token, UnlinkPending = true };
        SetState(ClientState.UnlinkPending);
        await Save();
        if (Online)
        {
            await SendPending(new() { Type = "unlink" });
        }

        Notify();
    });

    private async Task Reset()
    {
        expiry?.Cancel();
        data = new();
        SetState(ClientState.Unpaired);
        Code = null;
        ExpiresAt = null;
        Emoji = [];
        PartnerOnline = false;
        await Save();
    }

    private Task OnConnected()
    {
        Log(ClientLogEvent.Connected);
        return Locked(async () =>
        {
            Error = null;
            Online = data.Token is null;
            if (data.Token is not null && (data.Confirmed || data.UnlinkPending))
            {
                await Send(new() { Type = "hello", V = 1, Token = data.Token });
            }

            Notify();
        });
    }

    private Task OnDisconnected(int? code)
    {
        Log(ClientLogEvent.Disconnected, closeCode: code);
        return Locked(async () =>
        {
            Online = false;
            PartnerOnline = false;
            if (State is ClientState.Creating or ClientState.Joining or ClientState.Comparing && !data.Confirmed)
            {
                await Reset();
            }

            if (code == 4000)
            {
                Error = "replaced";
            }

            Notify();
        });
    }

    private void OnConnectionException(Exception exception) => LogException(exception);

    private Task OnFrame(string json) => Locked(async () =>
    {
        Frame? frame;
        try
        {
            frame = Frame.Decode(json);
        }
        catch (JsonException exception)
        {
            LogException(exception);
            return;
        }

        if (frame is null)
        {
            return;
        }

        switch (frame.Type)
        {
            case "pair.code" when State == ClientState.Creating:
                Code = frame.Code;
                ExpiresAt = frame.ExpiresAt;
                expiry?.Cancel();
                expiry = new();
                var cancellationToken = expiry.Token;
                var wait = Math.Max(0, (frame.ExpiresAt ?? 0) - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await Task.Delay(TimeSpan.FromMilliseconds(wait), cancellationToken);
                        await CreateAsync();
                    }
                    catch (Exception exception) when (exception is OperationCanceledException or InvalidOperationException or System.Net.WebSockets.WebSocketException)
                    {
                        LogException(exception);
                    }
                });
                break;

            case "pair.joined" when State == ClientState.Creating && frame.PublicKey is not null:
                expiry?.Cancel();
                try
                {
                    data = data with { PartnerKey = frame.PublicKey };
                    _ = Key();
                    SetEmoji();
                    await Send(new() { Type = "pair.reveal", PublicKey = data.PublicKey });
                }
                catch (Exception exception) when (exception is CryptographicException or FormatException or ArgumentException)
                {
                    LogException(exception);
                    await Send(new() { Type = "pair.cancel" });
                    await Reset();
                    Error = "invalid_key";
                }

                break;

            case "pair.revealed" when State == ClientState.Joining && frame.PublicKey is not null && frame.Commitment is not null:
                try
                {
                    if (!CryptographicOperations.FixedTimeEquals(Crypto.Commitment(B(frame.PublicKey)), B(frame.Commitment)))
                    {
                        throw new CryptographicException();
                    }

                    data = data with { PartnerKey = frame.PublicKey };
                    _ = Key();
                    SetEmoji();
                }
                catch (Exception exception) when (exception is CryptographicException or FormatException or ArgumentException)
                {
                    LogException(exception);
                    await Send(new() { Type = "pair.cancel" });
                    await Reset();
                    Error = "commitment_mismatch";
                }

                break;

            case "pair.done" when State == ClientState.Comparing && data.Confirmed:
                Error = null;
                SetState(ClientState.Paired);
                Online = true;
                if (frame.SupportId is not null)
                {
                    data = data with { SupportId = frame.SupportId };
                }

                await Save();
                break;

            case "pair.failed":
                await Reset();
                Error = frame.Reason;
                break;

            case "ready":
                Error = null;
                Online = true;
                PartnerOnline = frame.PartnerOnline == true;
                if (data.UnlinkPending)
                {
                    await Send(new() { Type = "unlink" });
                }
                else
                {
                    if (frame.SupportId is not null)
                    {
                        data = data with { SupportId = frame.SupportId };
                        await Save();
                    }

                    SetState(ClientState.Paired);
                    if (data.Outgoing is not null)
                    {
                        await Send(new() { Type = "send", Id = data.Outgoing.Id, Box = data.Outgoing.Box });
                    }
                }

                break;

            case "presence":
                PartnerOnline = frame.PartnerOnline == true;
                break;

            case "message" when State == ClientState.Paired && frame.Id is not null && frame.Box is not null:
                LogMessageId(ClientLogEvent.MessageReceived, frame.Id);
                try
                {
                    var message = Crypto.Open(Key(), B(data.PartnerKey!), frame.Id, frame.Box);
                    if (data.LastReceivedId != frame.Id && (data.LastReceivedAt is null || message.SentAt >= data.LastReceivedAt))
                    {
                        data = data with
                        {
                            Received = new(frame.Id, message.Text, message.SentAt),
                            LastReceivedId = frame.Id,
                            LastReceivedAt = message.SentAt
                        };
                        await Save();
                    }
                }
                catch (Exception exception) when (exception is CryptographicException or FormatException or JsonException or ArgumentException)
                {
                    LogException(exception);
                }

                await Send(new() { Type = "ack", Id = frame.Id });
                break;

            case "sent" when data.Outgoing?.Id == frame.Id:
                data = data with { Outgoing = null };
                await Save();
                break;

            case "unlinked":
                await Reset();
                break;

            case "error":
                Error = frame.Code;
                if (frame.Code is "bad_request" or "bad_code" or "full" or "update_needed")
                {
                    Log(ClientLogEvent.RelayError, frame.Code);
                }

                if (frame.Code == "bad_request")
                {
                    connection.Reconnect();
                }
                else if (State is ClientState.Joining or ClientState.Creating)
                {
                    await Reset();
                }

                break;
        }

        Notify();
    });

    public async ValueTask DisposeAsync()
    {
        expiry?.Cancel();
        await connection.DisposeAsync();
        expiry?.Dispose();
        gate.Dispose();
    }
}
