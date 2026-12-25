using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System.Runtime.InteropServices;

namespace LittleHearts.Views;

public sealed partial class CodeEntry : UserControl
{
    [DllImport("user32.dll", EntryPoint = "GetCaretBlinkTime")]
    private static extern uint GetCaretBlinkTime();
    private readonly DispatcherTimer caretTimer = new();
    private bool caretVisible = true;
    public string Text => Input.Text;
    public event EventHandler? TextChanged;
    public event EventHandler? Submitted;
    public CodeEntry()
    {
        InitializeComponent();
        var blinkTime = GetCaretBlinkTime();
        if (blinkTime is > 0 and < uint.MaxValue)
        {
            caretTimer.Interval = TimeSpan.FromMilliseconds(blinkTime);
            caretTimer.Tick += (_, _) => { caretVisible = !caretVisible; Draw(); };
        }
        for (var i = 0; i < 6; i++)
        {
            Cells.ColumnDefinitions.Add(new ColumnDefinition());
            var cell = new Border { Width = 45, Height = 45, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4) };
            cell.BorderBrush = (Brush)Application.Current.Resources["TextControlBorderBrush"];
            cell.Background = (Brush)Application.Current.Resources["TextControlBackground"];
            cell.Child = new TextBlock { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FontSize = 22 };
            Grid.SetColumn(cell, i);
            Cells.Children.Add(cell);
        }
        Draw();
    }
    public void Clear() => Input.Text = "";
    public bool FocusInput() => Input.Focus(FocusState.Programmatic);
    private void OnTextChanged(object sender, TextChangedEventArgs e)
    {
        var old = Input.Text;
        var clean = new string(old.ToUpperInvariant().Where(c => "ABCDEFGHJKMNPQRSTUVWXYZ23456789".Contains(c)).Take(6).ToArray());
        if (old != clean)
        {
            var pos = Math.Min(Input.SelectionStart, clean.Length);
            Input.Text = clean;
            Input.SelectionStart = pos;
        }
        Draw();
        RestartCaret();
        TextChanged?.Invoke(this, EventArgs.Empty);
    }
    private void OnKeyDown(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
    {
        if (e.Key == Windows.System.VirtualKey.Enter)
        {
            e.Handled = true;
            Submitted?.Invoke(this, EventArgs.Empty);
        }
    }
    private void OnFocusChanged(object sender, RoutedEventArgs e)
    {
        RestartCaret();
        Draw();
    }
    private void OnSelectionChanged(object sender, RoutedEventArgs e)
    {
        RestartCaret();
        Draw();
    }
    private void RestartCaret()
    {
        caretTimer.Stop();
        caretVisible = true;
        if (Input.FocusState != FocusState.Unfocused && caretTimer.Interval > TimeSpan.Zero)
            caretTimer.Start();
    }
    private void Draw()
    {
        if (Cells is null || Input is null)
            return;
        for (var i = 0; i < Cells.Children.Count; i++)
        {
            var cell = (Border)Cells.Children[i];
            var active = Input.FocusState != FocusState.Unfocused && i == Math.Min(Input.SelectionStart, 5);
            ((TextBlock)cell.Child).Text = i < Input.Text.Length ? Input.Text[i].ToString() : active && caretVisible ? "|" : "";
            cell.BorderBrush = (Brush)Application.Current.Resources[active ? "AccentFillColorDefaultBrush" : "TextControlBorderBrush"];
            cell.BorderThickness = new Thickness(Input.FocusState != FocusState.Unfocused && i == Math.Min(Input.SelectionStart, 5) ? 2 : 1);
        }
    }
}

