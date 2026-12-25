using System.Diagnostics;

namespace LittleHearts.Core;

public static class UninstallUnlink
{
    public static async Task<bool> RunAsync(CoupleClient client, TimeSpan timeout)
    {
        var elapsed = Stopwatch.StartNew();
        try
        {
            await client.StartAsync().WaitAsync(timeout);
            var remaining = timeout - elapsed.Elapsed;
            if (client.State == ClientState.Paired && remaining > TimeSpan.Zero)
                await client.UnlinkAsync().WaitAsync(remaining);
            while ((client.State == ClientState.UnlinkPending || client.CancelPending) && elapsed.Elapsed < timeout)
            {
                remaining = timeout - elapsed.Elapsed;
                if (remaining > TimeSpan.Zero)
                    await Task.Delay(remaining < TimeSpan.FromMilliseconds(50) ? remaining : TimeSpan.FromMilliseconds(50));
            }
        }
        catch (Exception) { return false; }
        return client.State == ClientState.Unpaired && !client.CancelPending;
    }
}
