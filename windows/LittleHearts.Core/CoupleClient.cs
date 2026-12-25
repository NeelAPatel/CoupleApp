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
    private bool profileSupported;
    private CancellationTokenSource? expiry;
    private CancellationTokenSource? clearTimer;

    public ClientState State
    {
        get; private set;
    }
    public bool Online
    {
        get; private set;
    }
    public bool CancelPending => data.CancelToken is not null;
    public bool PairConfirmationSent => State == ClientState.Comparing && data.Confirmed;
    public bool PartnerOnline
    {
        get; private set;
    }
    public string? Code
    {
        get; private set;
    }
    public string? SupportId => data.SupportId;
    public long? ExpiresAt
    {
        get; private set;
    }
    public string[] Emoji { get; private set; } = [];
    public string? Error
    {
        get; private set;
    }
    public StoredMessage? Received => data.Received;
    public OutgoingMessage? Outgoing => data.Outgoing;
    public PartnerProfile Profile => new(
        data.Profile is { Name: not "Partner" } profile && !string.IsNullOrWhiteSpace(profile.Name)
            ? profile.Name : !string.IsNullOrWhiteSpace(data.PartnerName) ? data.PartnerName : "Partner",
        (data.PartnerAvatarOverride == "" || Crypto.IsValidAvatar(data.PartnerAvatarOverride)) ? data.PartnerAvatarOverride : Crypto.IsValidAvatar(data.PartnerAvatar) ? data.PartnerAvatar : DefaultAvatar);
    /// <summary>Shown for the partner until their first message brings their own.</summary>
    private static readonly string DefaultAvatar = new AppSettings().Avatar;
    public string? PartnerAvatarOverride => data.PartnerAvatarOverride;
    public string PartnerOwnAvatar => Crypto.IsValidAvatar(data.PartnerAvatar) ? data.PartnerAvatar! : DefaultAvatar;
    public bool HasPartnerSentAvatar => Crypto.IsValidAvatar(data.PartnerAvatar);
    public bool HasPartnerNameOverride => data.Profile is { Name: not "Partner" } profile && !string.IsNullOrWhiteSpace(profile.Name);
    public bool AboutYouCompleted => data.AboutYouCompleted;
    public AppSettings Settings => data.Settings ?? new();
    public string? OwnName => data.OwnName;
    public string? PartnerName => data.PartnerName;
    public SentMessage? LastSent => data.LastSent;
    public event Action? Changed;

    public CoupleClient(Uri url, IClientStorage storage, IClientLogger? logger = null)
    {
        this.storage = storage;
        this.logger = logger is null ? null : new(logger);
        if (storage is IKeyCopyStorage copies)
            copies.Diagnostic = message => Log(ClientLogEvent.Storage, message);
        connection = new(url);
        connection.Connected += OnConnected;
        connection.Received += OnFrame;
        connection.Disconnected += OnDisconnected;
        connection.Faulted += OnConnectionException;
    }

    public async Task StartAsync()
    {
        data = await storage.LoadAsync() ?? new();
        if (data.UnlinkPending)
        {
            if (storage is IKeyCopyStorage copies)
                await copies.DeleteKeyCopiesAsync();
            data = new()
            {
                Token = data.Token,
                UnlinkPending = true,
                Settings = Settings with
                {
                    Avatar = ""
                }
            };
            logger?.Erase();
            await Save();
        }
        // Only pairings explicitly marked by this version are subject to recovery.
        if (data.PairingUnfinished && data.Token is not null)
        {
            data = data with
            {
                CancelToken = data.Token
            };
            await Reset();
        }
        await ScheduleClear();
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

    public Task SetOwnNameAsync(string? name) => Locked(async () =>
    {
        var normalized = name is null ? null : Crypto.NormalizeName(name) ?? throw new ArgumentException("Invalid name", nameof(name));
        data = data with
        {
            OwnName = normalized
        };
        await Save();
        Notify();
    });

    public Task CompleteAboutYouAsync(string? name, string avatar) => Locked(async () =>
    {
        var normalized = Crypto.NormalizeName(name) ?? throw new ArgumentException("Invalid name", nameof(name));
        if (avatar != "" && !Crypto.IsValidAvatar(avatar))
            throw new ArgumentException("Invalid avatar", nameof(avatar));
        var firstCompletion = !data.AboutYouCompleted;
        data = data with
        {
            OwnName = normalized,
            Settings = Settings with
            {
                Avatar = avatar
            },
            AboutYouCompleted = true,
            PairingUnfinished = false
        };
        await Save();
        if (firstCompletion)
            await SendProfileIfEligible();
        Notify();
    });

    public Task SkipAboutYouAsync(string defaultName) => Locked(async () =>
    {
        var firstCompletion = !data.AboutYouCompleted;
        data = data with
        {
            OwnName = Crypto.NormalizeName(defaultName) ?? throw new ArgumentException("Invalid name", nameof(defaultName)),
            AboutYouCompleted = true,
            PairingUnfinished = false
        };
        await Save();
        if (firstCompletion)
            await SendProfileIfEligible();
        Notify();
    });

    public Task SetProfileAsync(PartnerProfile profile) => Locked(async () =>
    {
        ArgumentNullException.ThrowIfNull(profile);
        var normalized = string.IsNullOrWhiteSpace(profile.Name) ? "Partner" : Crypto.NormalizeName(profile.Name) ?? throw new ArgumentException("Invalid name", nameof(profile));
        if (profile.Avatar is not null && profile.Avatar != "" && !Crypto.IsValidAvatar(profile.Avatar))
            throw new ArgumentException("Invalid avatar", nameof(profile));
        data = data with
        {
            Profile = normalized == "Partner" ? null : new PartnerProfile(normalized),
            PartnerAvatarOverride = profile.Avatar
        };
        await Save();
        Notify();
    });

    public Task ResetPartnerProfileAsync() => Locked(async () =>
    {
        data = data with
        {
            Profile = null,
            PartnerAvatarOverride = null
        };
        await Save();
        Notify();
    });

    public Task SetSettingsAsync(AppSettings settings) => Locked(async () =>
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (!Enum.IsDefined(settings.Theme) || !Enum.IsDefined(settings.AutoClear) || !(string.IsNullOrEmpty(settings.Avatar) || Crypto.IsValidAvatar(settings.Avatar)))
            throw new ArgumentOutOfRangeException(nameof(settings));
        data = data with
        {
            Settings = settings
        };
        await ScheduleClear();
        await Save();
        Notify();
    });

    private async Task ScheduleClear()
    {
        clearTimer?.Cancel();
        clearTimer?.Dispose();
        clearTimer = null;
        if (data.Received is null)
            return;
        // Older state has no receipt time; the message timestamp is the best available fallback.
        var remaining = MessageExpiry.Remaining(Settings.AutoClear, data.ReceivedAt ?? data.Received.SentAt, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        if (remaining is null)
            return;
        if (remaining == TimeSpan.Zero)
        {
            data = data with
            {
                Received = null,
                ReceivedAt = null
            };
            await Save();
            return;
        }
        clearTimer = new CancellationTokenSource();
        var token = clearTimer.Token;
        _ = ClearAfterDelay(remaining.Value, token);
    }

    private async Task ClearAfterDelay(TimeSpan delay, CancellationToken token)
    {
        try
        {
            await Task.Delay(delay, token);
            await gate.WaitAsync(token);
            try
            {
                if (token.IsCancellationRequested)
                    return;
                data = data with
                {
                    Received = null,
                    ReceivedAt = null
                };
                await Save();
                Notify();
            }
            finally { gate.Release(); }
        }
        catch (OperationCanceledException) { }
    }

    private async Task SendPending(Frame frame)
    {
        try
        {
            await Send(frame);
        }
        catch (Exception exception) when (exception is System.Net.WebSockets.WebSocketException or IOException or ObjectDisposedException)
        {
            LogException(exception);
            if (frame.Type == "send" && data.LastSent is { } lastSent && lastSent.Id == frame.Id)
            {
                data = data with
                {
                    LastSent = lastSent with
                    {
                        Status = SendStatus.Held
                    }
                };
                await Save();
            }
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

    public Task CreateAsync() => CreateAsync("user");

    public void LogCreateClick(string handler, string focus, string input)
        => Log(ClientLogEvent.PairCreateClick, $"{handler} {focus} {input}");

    private Task CreateAsync(string source)
    {
        Log(ClientLogEvent.PairCreateRequested, source);
        return Locked(async () =>
    {
        if (CancelPending || !connection.IsConnected || State is not (ClientState.Unpaired or ClientState.Creating))
        {
            throw new InvalidOperationException();
        }

        var keys = Crypto.GenerateKeys();
        data = new()
        {
            Settings = data.Settings,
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
        Log(ClientLogEvent.PairCreateSent, source);
        Notify();
    });
    }

    public Task JoinAsync(string code) => Locked(async () =>
    {
        if (CancelPending || !connection.IsConnected || State != ClientState.Unpaired)
        {
            throw new InvalidOperationException();
        }

        var keys = Crypto.GenerateKeys();
        data = new()
        {
            Settings = data.Settings,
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

        data = data with
        {
            Confirmed = true,
            PairingUnfinished = true
        };
        await Save();
        await Send(new()
        {
            Type = "pair.confirm"
        });
        Notify();
    });

    public Task CancelAsync() => Locked(async () =>
    {
        if (State is ClientState.Creating or ClientState.Joining or ClientState.Comparing or ClientState.Paired)
        {
            if (data.Confirmed && data.Token is not null)
            {
                data = data with
                {
                    CancelToken = data.Token
                };
                await Reset();
                connection.Reconnect();
            }
            else
            {
                try
                {
                    await Send(new()
                    {
                        Type = "pair.cancel"
                    });
                }
                catch (Exception e) when (e is System.Net.WebSockets.WebSocketException or IOException or ObjectDisposedException) { LogException(e); }
                await Reset();
            }
            Notify();
        }
    });

    public async Task QuitAsync()
    {
        if (data.PairingUnfinished || State is ClientState.Creating or ClientState.Joining or ClientState.Comparing)
        {
            await CancelAsync();
            // Give an online cancel-token handshake time to send unlink; the token
            // remains durable if the relay cannot be reached before shutdown.
            for (var i = 0; i < 50 && CancelPending; i++)
                await Task.Delay(100);
        }
    }

    private async Task SendProfileIfEligible()
    {
        if (!profileSupported || !Online || State != ClientState.Paired || !data.AboutYouCompleted || data.CancelToken is not null || data.UnlinkPending)
            return;
        var senderName = data.OwnName;
#if DEBUG
        senderName ??= Crypto.NormalizeName(Environment.GetEnvironmentVariable("LITTLEHEARTS_TEST_NAME"));
#endif
        var box = Crypto.SealProfile(Key(), B(data.PublicKey!), new(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), Settings.Avatar ?? "", senderName));
        await SendPending(new()
        {
            Type = "profile",
            Box = box
        });
    }

    public Task SendMessageAsync(string text) => Locked(async () =>
    {
        if (State != ClientState.Paired)
        {
            throw new InvalidOperationException();
        }

        var id = Guid.NewGuid().ToString();
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var senderName = data.OwnName;
#if DEBUG
        senderName ??= Crypto.NormalizeName(Environment.GetEnvironmentVariable("LITTLEHEARTS_TEST_NAME"));
#endif
        var box = Crypto.Seal(Key(), B(data.PublicKey!), id, new(text, now, Settings.Avatar ?? "", senderName));
        data = data with
        {
            Outgoing = new(id, box),
            LastSent = new(id, text, now, Online ? SendStatus.Sending : SendStatus.Held)
        };
        await Save();
        if (Online)
        {
            await SendPending(new()
            {
                Type = "send",
                Id = id,
                Box = box
            });
        }

        Notify();
    });

    public Task ClearAsync() => Locked(async () =>
    {
        data = data with
        {
            Received = null,
            ReceivedAt = null
        };
        await ScheduleClear();
        await Save();
        Notify();
    });

    public Task UnlinkAsync() => Locked(async () =>
    {
        if (State != ClientState.Paired)
        {
            throw new InvalidOperationException();
        }

        if (storage is IKeyCopyStorage copies)
            await copies.DeleteKeyCopiesAsync();
        data = new()
        {
            Token = data.Token,
            UnlinkPending = true,
            Settings = Settings with
            {
                Avatar = ""
            }
        };
        await ScheduleClear();
        Code = null;
        ExpiresAt = null;
        Emoji = [];
        SetState(ClientState.UnlinkPending);
        logger?.Erase();
        await Save();
        if (Online)
        {
            await SendPending(new()
            {
                Type = "unlink"
            });
        }

        Notify();
    });

    private async Task Reset()
    {
        if (storage is IKeyCopyStorage copies)
            await copies.DeleteKeyCopiesAsync();
        var erase = data.PartnerKey is not null || data.UnlinkPending || data.CancelToken is not null;
        expiry?.Cancel();
        data = new()
        {
            Settings = Settings with
            {
                Avatar = ""
            },
            CancelToken = data.CancelToken
        };
        await ScheduleClear();
        SetState(ClientState.Unpaired);
        if (erase)
            logger?.Erase();
        Code = null;
        ExpiresAt = null;
        Emoji = [];
        PartnerOnline = false;
        Online = connection.IsConnected;
        await Save();
    }

    private Task OnConnected()
    {
        Log(ClientLogEvent.Connected);
        return Locked(async () =>
        {
            Error = null;
            Online = data.Token is null && data.CancelToken is null;
            if (data.CancelToken is not null)
                await Send(new()
                {
                    Type = "hello",
                    V = 1,
                    Token = data.CancelToken
                });
            else if (data.Token is not null && (data.Confirmed || data.UnlinkPending))
            {
                await Send(new()
                {
                    Type = "hello",
                    V = 1,
                    Token = data.Token
                });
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
            profileSupported = false;
            PartnerOnline = false;
            if (data.Outgoing is not null && data.LastSent?.Id == data.Outgoing.Id)
            {
                data = data with
                {
                    LastSent = data.LastSent with
                    {
                        Status = SendStatus.Held
                    }
                };
                await Save();
            }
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

    private async Task MarkHeldMessageSentIfDelivered()
    {
        if (PartnerOnline && data.Outgoing is null && data.LastSent is { Status: SendStatus.Held } lastSent)
        {
            data = data with
            {
                LastSent = lastSent with
                {
                    Status = SendStatus.Sent
                }
            };
            await Save();
        }
    }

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

        if (data.CancelToken is not null)
        {
            if (frame.Type == "ready")
                await Send(new()
                {
                    Type = "unlink"
                });
            else if (frame.Type == "unlinked")
            {
                data = data with
                {
                    CancelToken = null
                };
                await Save();
                Online = connection.IsConnected;
                Notify();
            }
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
                var localTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                var wait = Math.Max(0, (frame.ExpiresAt ?? 0) - localTime);
                logger?.Write(new(DateTimeOffset.UtcNow, ClientLogEvent.PairCodeReceived, ExpiresAt: frame.ExpiresAt, LocalTime: localTime, Wait: wait));
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await Task.Delay(TimeSpan.FromMilliseconds(wait), cancellationToken);
                        Log(ClientLogEvent.PairExpiryFired);
                        await CreateAsync("timer");
                    }
                    catch (Exception exception) when (exception is OperationCanceledException or InvalidOperationException or System.Net.WebSockets.WebSocketException)
                    {
                        if (exception is OperationCanceledException)
                            Log(ClientLogEvent.PairExpiryCancelled);
                        LogException(exception);
                    }
                });
                break;

            case "pair.joined" when State == ClientState.Creating && frame.PublicKey is not null:
                expiry?.Cancel();
                try
                {
                    data = data with
                    {
                        PartnerKey = frame.PublicKey
                    };
                    _ = Key();
                    SetEmoji();
                    await Send(new()
                    {
                        Type = "pair.reveal",
                        PublicKey = data.PublicKey
                    });
                }
                catch (Exception exception) when (exception is CryptographicException or FormatException or ArgumentException)
                {
                    LogException(exception);
                    await Send(new()
                    {
                        Type = "pair.cancel"
                    });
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

                    data = data with
                    {
                        PartnerKey = frame.PublicKey
                    };
                    _ = Key();
                    SetEmoji();
                }
                catch (Exception exception) when (exception is CryptographicException or FormatException or ArgumentException)
                {
                    LogException(exception);
                    await Send(new()
                    {
                        Type = "pair.cancel"
                    });
                    await Reset();
                    Error = "commitment_mismatch";
                }

                break;

            case "pair.done" when State == ClientState.Comparing && data.Confirmed:
                Error = null;
                // Relay pairing is complete even if the About you screen is not.
                data = data with
                {
                    PairingUnfinished = false
                };
                SetState(ClientState.Paired);
                Online = true;
                PartnerOnline = true;
                profileSupported = frame.Profile == true;
                if (frame.SupportId is not null)
                {
                    data = data with
                    {
                        SupportId = frame.SupportId
                    };
                }

                await Save();
                break;

            case "pair.failed":
                // A renewal can expire the previous pair before its new code arrives.
                if (frame.Reason == "expired" && State == ClientState.Creating && Code is null)
                    break;
                await Reset();
                Error = frame.Reason;
                break;

            case "ready":
                Error = null;
                if (data.KeptForReinstall)
                {
                    data = data with
                    {
                        KeptForReinstall = false
                    };
                    await Save();
                }
                Online = true;
                PartnerOnline = frame.PartnerOnline == true;
                await MarkHeldMessageSentIfDelivered();
                profileSupported = frame.Profile == true;
                if (data.UnlinkPending)
                {
                    await Send(new()
                    {
                        Type = "unlink"
                    });
                }
                else
                {
                    if (frame.SupportId is not null)
                    {
                        data = data with
                        {
                            SupportId = frame.SupportId
                        };
                        await Save();
                    }

                    SetState(ClientState.Paired);
                    await SendProfileIfEligible();
                    if (data.Outgoing is not null)
                    {
                        if (data.LastSent?.Id == data.Outgoing.Id)
                        {
                            data = data with
                            {
                                LastSent = data.LastSent with
                                {
                                    Status = SendStatus.Sending
                                }
                            };
                            await Save();
                        }
                        await Send(new()
                        {
                            Type = "send",
                            Id = data.Outgoing.Id,
                            Box = data.Outgoing.Box
                        });
                    }
                }

                break;

            case "presence":
                PartnerOnline = frame.PartnerOnline == true;
                await MarkHeldMessageSentIfDelivered();
                break;

            case "profile" when State == ClientState.Paired && frame.Box is not null:
                try
                {
                    var profile = Crypto.OpenProfile(Key(), B(data.PartnerKey!), frame.Box);
                    if (data.PartnerProfileAt is null || profile.SentAt >= data.PartnerProfileAt)
                    {
                        data = data with
                        {
                            PartnerProfileAt = profile.SentAt,
                            PartnerAvatar = profile.Avatar == "" ? null : profile.Avatar ?? data.PartnerAvatar,
                            PartnerName = profile.Name ?? data.PartnerName
                        };
                        await Save();
                    }
                }
                catch (Exception exception) when (exception is CryptographicException or FormatException or JsonException or ArgumentException or InvalidOperationException) { }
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
                            ReceivedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                            LastReceivedId = frame.Id,
                            LastReceivedAt = message.SentAt,
                            PartnerAvatar = data.PartnerProfileAt is null || message.SentAt >= data.PartnerProfileAt ? (message.Avatar == "" ? null : message.Avatar ?? data.PartnerAvatar) : data.PartnerAvatar,
                            PartnerName = data.PartnerProfileAt is null || message.SentAt >= data.PartnerProfileAt ? message.Name ?? data.PartnerName : data.PartnerName,
                            PartnerProfileAt = data.PartnerProfileAt is null || message.SentAt >= data.PartnerProfileAt ? message.SentAt : data.PartnerProfileAt
                        };
                        await Save();
                        await ScheduleClear();
                    }
                }
                catch (Exception exception) when (exception is CryptographicException or FormatException or JsonException or ArgumentException)
                {
                    LogException(exception);
                }

                await Send(new()
                {
                    Type = "ack",
                    Id = frame.Id
                });
                break;

            case "sent" when data.Outgoing?.Id == frame.Id:
                data = data with
                {
                    Outgoing = null,
                    LastSent = data.LastSent is { } lastSent && lastSent.Id == frame.Id ? lastSent with
                    {
                        Status = PartnerOnline ? SendStatus.Sent : SendStatus.Held
                    } : data.LastSent
                };
                await Save();
                break;

            case "unlinked":
                if (data.KeptForReinstall)
                    data = new ClientData();
                await Reset();
                break;

            case "error":
                Error = frame.Code;
                if (data.Outgoing is not null && data.LastSent?.Id == data.Outgoing.Id)
                {
                    data = data with
                    {
                        LastSent = data.LastSent with
                        {
                            Status = SendStatus.Error
                        }
                    };
                    await Save();
                }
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
        clearTimer?.Cancel();
        await connection.DisposeAsync();
        if (logger is not null)
            await logger.DrainAsync();
        expiry?.Dispose();
        clearTimer?.Dispose();
        gate.Dispose();
    }
}
