using System.Diagnostics;

namespace LittleHearts.Core;

public static class UninstallProcesses
{
    public static async Task StopOthersAsync(string executablePath, TimeSpan gracePeriod)
    {
        var path = Path.GetFullPath(executablePath);
        var processes = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(path));
        try
        {
            var others = new List<Process>();
            foreach (var process in processes)
            {
                if (process.Id == Environment.ProcessId)
                    continue;
                try
                {
                    if (string.Equals(process.MainModule?.FileName, path, StringComparison.OrdinalIgnoreCase))
                        others.Add(process);
                }
                catch (InvalidOperationException) { /* Already exited. */ }
                catch (System.ComponentModel.Win32Exception) when (process.HasExited) { }
            }
            await Task.WhenAll(others.Select(process => StopAsync(process, gracePeriod)));
        }
        finally
        {
            foreach (var process in processes)
                process.Dispose();
        }
    }

    private static async Task StopAsync(Process process, TimeSpan gracePeriod)
    {
        try
        {
            await process.WaitForExitAsync().WaitAsync(gracePeriod);
        }
        catch (TimeoutException)
        {
            try
            {
                process.Kill();
            }
            catch (InvalidOperationException) { /* Already exited. */ }
            await process.WaitForExitAsync();
        }
    }
}
