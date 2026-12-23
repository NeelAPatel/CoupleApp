using LittleHearts.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Diagnostics;

namespace LittleHearts.Views;

public sealed partial class UnpairedView : UserControl
{
    private CoupleClient? client;
    private string? logPath;

    public UnpairedView()
    {
        InitializeComponent();
    }

    public void Initialize(CoupleClient coupleClient, string path)
    {
        client = coupleClient;
        logPath = path;
        Update();
    }

    public void Update()
    {
        if (client is null)
        {
            return;
        }

        ConnectionStatusText.Text = client.Online ? "Connected" : "Connecting…";
        CreateCodeButton.IsEnabled = client.Online;
        JoinButton.IsEnabled = client.Online;
        ClientErrorText.Text = Helpers.Error(client.Error);
        ClientErrorText.Visibility = string.IsNullOrEmpty(ClientErrorText.Text)
            ? Visibility.Collapsed
            : Visibility.Visible;
    }

    private async void OnCreateCodeClick(object sender, RoutedEventArgs args)
    {
        ActionErrorText.Visibility = Visibility.Collapsed;

        try
        {
            await client!.CreateAsync();
        }
        catch (Exception)
        {
            ActionErrorText.Visibility = Visibility.Visible;
        }
    }

    private async void OnJoinClick(object sender, RoutedEventArgs args)
    {
        ActionErrorText.Visibility = Visibility.Collapsed;

        try
        {
            await client!.JoinAsync(CodeTextBox.Text.Trim());
        }
        catch (Exception)
        {
            ActionErrorText.Visibility = Visibility.Visible;
        }
    }

    private void OnSendLogClick(object sender, RoutedEventArgs args)
    {
        Helpers.OpenLog(logPath);
    }
}

internal static class Helpers
{
    public static void OpenLog(string? path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"")
            {
                UseShellExecute = true
            });
        }
        catch (Exception)
        {
        }
    }

    public static string Error(string? error)
    {
        return error switch
        {
            "bad_code" => "Code not valid",
            "full" => "Server is full",
            "replaced" => "Opened somewhere else. Restart to use it here.",
            "update_needed" => "Please update Little Hearts to continue.",
            "cancelled" => "Pairing cancelled.",
            "expired" => "Code expired.",
            "commitment_mismatch" => "Could not verify your partner.",
            "invalid_key" => "Could not verify your partner.",
            null or "" => "",
            _ => "Something went wrong. Please try again."
        };
    }

    public static string FormatCode(string? code)
    {
        var normalized = new string((code ?? string.Empty)
            .Where(char.IsLetterOrDigit)
            .Take(8)
            .ToArray())
            .ToUpperInvariant();

        return normalized.Length == 8
            ? $"{normalized[..4]}-{normalized[4..]}"
            : normalized;
    }
}
