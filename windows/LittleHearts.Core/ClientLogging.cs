using System.Globalization;
using System.Text;

namespace LittleHearts.Core;

public enum ClientLogEvent
{
    Storage,
    Connected,
    Disconnected,
    StateChanged,
    RelayError,
    Exception,
    MessageSent,
    MessageReceived,
    MessageAcknowledged,
    SendAnimation,
    PairCreateSent,
    PairCreateRequested,
    PairCreateClick,
    PairCodeReceived,
    PairExpiryFired,
    PairExpiryCancelled
}

public sealed record ClientLogEntry(
    DateTimeOffset Timestamp,
    ClientLogEvent Event,
    string? Value = null,
    int? CloseCode = null,
    long? ExpiresAt = null,
    long? LocalTime = null,
    long? Wait = null);

public interface IClientLogger
{
    void Write(ClientLogEntry entry);
}

public interface IErasableClientLogger : IClientLogger
{
    void Erase();
}

public sealed class NonBlockingClientLogger
{
    private readonly object gate = new();
    private readonly IClientLogger target;
    private readonly Action<Action> queue;
    private long epoch;
    private int pending;

    public NonBlockingClientLogger(IClientLogger sink) : this(sink, action => ThreadPool.QueueUserWorkItem(_ => action())) { }
    internal NonBlockingClientLogger(IClientLogger sink, Action<Action> queue)
    {
        target = sink;
        this.queue = queue;
    }

    public void Write(ClientLogEntry entry)
    {
        try
        {
            long captured;
            lock (gate)
                captured = epoch;
            Interlocked.Increment(ref pending);
            queue(() =>
            {
                try
                {
                    lock (gate)
                        if (epoch == captured)
                            target.Write(entry);
                }
                catch (Exception)
                {
                    // Diagnostics must not affect the client.
                }
                finally
                {
                    Interlocked.Decrement(ref pending);
                }
            });
        }
        catch (Exception)
        {
            // Diagnostics must not affect the client.
        }
    }

    // Waits for queued writes, so the log file is free once the client is closed.
    // Gives up after two seconds rather than holding up Quit.
    public async Task DrainAsync()
    {
        for (var i = 0; i < 200 && Volatile.Read(ref pending) > 0; i++)
            await Task.Delay(10).ConfigureAwait(false);
    }

    public void Erase()
    {
        lock (gate)
        {
            epoch++;
            try
            {
                (target as IErasableClientLogger)?.Erase();
            }
            catch (Exception) { /* Diagnostics must not affect the client. */ }
        }
    }
}

public sealed class RotatingFileClientLogger(string path) : IErasableClientLogger
{
    public const long MaxBytes = 256 * 1024;
    private static readonly HashSet<string> RelayErrorCodes = ["bad_request", "bad_code", "full", "update_needed"];
    private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);
    private readonly object gate = new();
    public string Path { get; } = System.IO.Path.GetFullPath(path);

    public void Erase()
    {
        lock (gate)
        {
            var directory = System.IO.Path.GetDirectoryName(Path)!;
            foreach (var pattern in new[] { "app.log", "app.log.1", "debug.log", "notification-avatar-*.png", "state.dat.*.tmp" })
            {
                try
                {
                    foreach (var file in Directory.EnumerateFiles(directory, pattern))
                        try
                        {
                            File.Delete(file);
                        }
                        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            }
        }
    }

    public void Write(ClientLogEntry entry)
    {
        var detail = FormatDetail(entry);
        if (detail is null)
        {
            return;
        }

        var line = $"{entry.Timestamp.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)} {detail}{Environment.NewLine}";
        var bytes = Utf8NoBom.GetBytes(line);
        if (bytes.Length > MaxBytes)
        {
            return;
        }

        lock (gate)
        {
            var directory = System.IO.Path.GetDirectoryName(Path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            if (File.Exists(Path) && new FileInfo(Path).Length + bytes.Length > MaxBytes)
            {
                File.Move(Path, Path + ".1", true);
            }

            File.AppendAllText(Path, line, Utf8NoBom);
        }
    }

    private static string? FormatDetail(ClientLogEntry entry)
    {
        return entry.Event switch
        {
            ClientLogEvent.Storage when entry.Value == "State restored from local key copy" => "state restored from local key copy",
            ClientLogEvent.Storage when entry.Value?.StartsWith("Key copy write failed: ", StringComparison.Ordinal) == true => "key copy write failed",
            ClientLogEvent.Connected => "connected",
            ClientLogEvent.Disconnected => entry.CloseCode is int code
                ? $"disconnected close_code={code.ToString(CultureInfo.InvariantCulture)}"
                : "disconnected close_code=none",
            ClientLogEvent.StateChanged when Enum.TryParse<ClientState>(entry.Value, false, out var state)
                && Enum.IsDefined(state) => $"state {state}",
            ClientLogEvent.RelayError when entry.Value is not null && RelayErrorCodes.Contains(entry.Value)
                => $"relay_error {entry.Value}",
            ClientLogEvent.Exception when IsSafeTypeName(entry.Value)
                => $"exception {entry.Value}",
            ClientLogEvent.MessageSent when IsMessageId(entry.Value)
                => $"message_sent {entry.Value}",
            ClientLogEvent.MessageReceived when IsMessageId(entry.Value)
                => $"message_received {entry.Value}",
            ClientLogEvent.MessageAcknowledged when IsMessageId(entry.Value)
                => $"message_acked {entry.Value}",
            ClientLogEvent.SendAnimation when entry.Value is not null && System.Text.RegularExpressions.Regex.IsMatch(entry.Value, @"^(Direct|Gravity|Basic) (TypedText|MessageBox) (True|False) [0-9]+$") => $"send_animation {entry.Value}",
            ClientLogEvent.PairCreateSent when entry.Value is "user" or "timer" => $"pair.create sent by={entry.Value}",
            ClientLogEvent.PairCreateRequested when entry.Value is "user" or "timer" => $"pair.create requested by={entry.Value}",
            ClientLogEvent.PairCreateClick when entry.Value is not null && System.Text.RegularExpressions.Regex.IsMatch(entry.Value, @"\A(OnNewCodeClick|OnCreateCodeClick) (Unfocused|Pointer|Keyboard|Programmatic) (none|pointer|Enter|Space)\z") => $"pair.create click {entry.Value}",
            ClientLogEvent.PairCodeReceived when entry.LocalTime is long localTime && entry.Wait is long wait
                => $"pair.code received expires_at={entry.ExpiresAt?.ToString(CultureInfo.InvariantCulture) ?? "none"} local_time={localTime.ToString(CultureInfo.InvariantCulture)} wait_ms={wait.ToString(CultureInfo.InvariantCulture)}",
            ClientLogEvent.PairExpiryFired => "pair.expiry fired",
            ClientLogEvent.PairExpiryCancelled => "pair.expiry cancelled",
            _ => null
        };
    }

    private static bool IsMessageId(string? value)
        => Guid.TryParseExact(value, "D", out var id)
            && string.Equals(id.ToString("D"), value, StringComparison.OrdinalIgnoreCase);

    private static bool IsSafeTypeName(string? value)
        => !string.IsNullOrEmpty(value)
            && value.Length <= 128
            && value.All(character => char.IsAsciiLetterOrDigit(character) || character is '.' or '+' or '_');
}

