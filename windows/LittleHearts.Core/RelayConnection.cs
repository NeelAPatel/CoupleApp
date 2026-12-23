using System.Net.WebSockets;
using System.Text;

namespace LittleHearts.Core;

public sealed class RelayConnection(Uri uri) : IAsyncDisposable
{
    private readonly CancellationTokenSource stop = new();
    private readonly SemaphoreSlim sendLock = new(1,1);
    private ClientWebSocket? socket;
    private Task? loop;
    public event Func<Task>? Connected;
    public event Func<string,Task>? Received;
    public event Func<int?,Task>? Disconnected;
    public bool IsConnected => socket?.State == WebSocketState.Open;
    public void Start() { loop ??= RunAsync(); }
    public async Task SendAsync(string text, CancellationToken ct = default) { await sendLock.WaitAsync(ct); try { var s = socket; if (s?.State != WebSocketState.Open) throw new WebSocketException("Not connected"); await s.SendAsync(Encoding.UTF8.GetBytes(text), WebSocketMessageType.Text, true, ct); } finally { sendLock.Release(); } }
    public void Reconnect() => socket?.Abort();
    private async Task RunAsync()
    {
        int attempt = 0; int[] delays = [1,2,4,8,16,30];
        while (!stop.IsCancellationRequested)
        {
            int? closeCode = null; bool connected = false;
            using var s = new ClientWebSocket(); socket = s;
            try
            {
                await s.ConnectAsync(uri, stop.Token); connected = true; attempt = 0;
                long pong = Environment.TickCount64;
                using var session = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
                var keepalive = Task.Run(async () => { try { while (!session.IsCancellationRequested) { await Task.Delay(TimeSpan.FromSeconds(30), session.Token); if (Environment.TickCount64 - Interlocked.Read(ref pong) >= 60000) { s.Abort(); break; } await SendAsync("ping", session.Token); } } catch (Exception e) when (e is OperationCanceledException or WebSocketException or ObjectDisposedException) { s.Abort(); } });
                try
                {
                    if (Connected is not null) await Connected();
                    var buffer = new byte[8192];
                    while (s.State == WebSocketState.Open)
                    {
                        using var data = new MemoryStream(); WebSocketReceiveResult result;
                        do { result = await s.ReceiveAsync(new ArraySegment<byte>(buffer), session.Token); if (result.MessageType == WebSocketMessageType.Close) break; if (data.Length + result.Count > 65536) throw new WebSocketException("Frame too large"); data.Write(buffer,0,result.Count); } while (!result.EndOfMessage);
                        if (result.MessageType == WebSocketMessageType.Close) { closeCode = (int?)result.CloseStatus; break; }
                        if (result.MessageType != WebSocketMessageType.Text) continue;
                        var text = Encoding.UTF8.GetString(data.ToArray());
                        if (text == "pong") Interlocked.Exchange(ref pong, Environment.TickCount64);
                        else if (Received is not null) await Received(text);
                    }
                }
                finally { session.Cancel(); await keepalive; }
            }
            catch (Exception e) when (e is WebSocketException or OperationCanceledException or IOException or ObjectDisposedException) { }
            finally { if (socket == s) socket = null; if (connected && Disconnected is not null) await Disconnected(closeCode); }
            if (stop.IsCancellationRequested || closeCode == 4000) break;
            try { await Task.Delay(TimeSpan.FromSeconds(delays[Math.Min(attempt++, delays.Length-1)]), stop.Token); } catch (OperationCanceledException) { break; }
        }
    }
    public async ValueTask DisposeAsync() { stop.Cancel(); socket?.Abort(); if (loop is not null) await loop; stop.Dispose(); sendLock.Dispose(); }
}
