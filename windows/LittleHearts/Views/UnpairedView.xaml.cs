using LittleHearts.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Diagnostics;

namespace LittleHearts.Views;

public sealed partial class UnpairedView : UserControl
{
    private CoupleClient? client;
    private readonly ButtonActivationTrace createActivation;
    public event Action? EnterCodeRequested;

    public UnpairedView()
    {
        InitializeComponent();
        ProductNameText.Text = WindowsBuildIdentity.Current.DisplayName;
        createActivation = new(CreateCodeButton);
    }

    public void Initialize(CoupleClient coupleClient, string path)
    {
        client = coupleClient;
        _ = path;
        Update();
    }

    public void Update()
    {
        if (client is null)
            return;
        CreateCodeButton.IsEnabled = client.Online && !client.CancelPending;
        EnterCodeButton.IsEnabled = !client.CancelPending;
        ClientErrorText.Text = Helpers.Error(client.Error);
        ClientErrorText.Visibility = string.IsNullOrEmpty(ClientErrorText.Text) ? Visibility.Collapsed : Visibility.Visible;
    }

    private async void OnCreateCodeClick(object sender, RoutedEventArgs args)
    {
        client?.LogCreateClick(nameof(OnCreateCodeClick), CreateCodeButton.FocusState.ToString(), createActivation.Consume());
        ActionErrorText.Visibility = Visibility.Collapsed;
        try
        {
            await client!.CreateAsync();
        }
        catch (Exception) { ActionErrorText.Visibility = Visibility.Visible; }
    }

    private void OnEnterClick(object sender, RoutedEventArgs args) => EnterCodeRequested?.Invoke();
}

internal static class Helpers
{
    public static void OpenLog(string? path)
    {
        if (string.IsNullOrEmpty(path))
            return;
        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = true });
        }
        catch (Exception) { }
    }

    public static string Error(string? error) => error switch
    {
        "bad_code" => "Code not valid",
        "full" => "Server is full",
        "replaced" => "Opened somewhere else. Restart to use it here.",
        "update_needed" => $"Please update {WindowsBuildIdentity.Current.DisplayName} to continue.",
        "cancelled" => "Pairing cancelled.",
        "expired" => "Code expired.",
        "commitment_mismatch" => "Could not verify your partner.",
        "invalid_key" => "Could not verify your partner.",
        null or "" => "",
        _ => "Something went wrong. Please try again."
    };

    public static string FormatCode(string? code)
    {
        var normalized = new string((code ?? string.Empty).Where(char.IsLetterOrDigit).Take(6).ToArray()).ToUpperInvariant();
        return normalized.Length == 6 ? $"{normalized[..3]}-{normalized[3..]}" : normalized;
    }
}
