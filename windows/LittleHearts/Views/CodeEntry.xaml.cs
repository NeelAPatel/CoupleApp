using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace LittleHearts.Views;

public sealed partial class CodeEntry : UserControl
{
    private readonly Microsoft.UI.Dispatching.DispatcherQueueTimer caretTimer;
    private bool caretVisible = true;
    private int previousLength;
    public string Text => Input.Text;
    public CodeEntry()
    {
        InitializeComponent();
        caretTimer = DispatcherQueue.CreateTimer();
        caretTimer.Interval = TimeSpan.FromMilliseconds(500);
        caretTimer.Tick += (_, _) => { caretVisible = !caretVisible; Draw(); };
        Unloaded += (_, _) => caretTimer.Stop();
        for (var i = 0; i < 6; i++)
        {
            var cell = new Border { Width = 45, Height = 45, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4) };
            cell.BorderBrush = (Brush)Application.Current.Resources["TextControlBorderBrush"];
            cell.Background = (Brush)Application.Current.Resources["TextControlBackground"];
            cell.Child = new TextBlock { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FontSize = 22 };
            Cells.Children.Add(cell);
        }
        Draw();
    }
    public void Clear() => Input.Text = "";
    public void FocusInput() => Input.Focus(FocusState.Programmatic);
    private void OnTextChanged(object sender, TextChangedEventArgs e)
    {
        var old = Input.Text;
        var clean = new string(old.ToUpperInvariant().Where(c => c is >= 'A' and <= 'Z' or >= '0' and <= '9').Take(6).ToArray());
        if (old != clean) { var pos = Math.Min(Input.SelectionStart, clean.Length); Input.Text = clean; Input.SelectionStart = pos; }
        Draw();
        if (clean.Length > previousLength && clean.Length <= Cells.Children.Count)
            Motion.Pop((FrameworkElement)Cells.Children[clean.Length - 1]);
        previousLength = clean.Length;
    }
    private void OnFocusChanged(object sender, RoutedEventArgs e) { caretVisible = true; if (Input.FocusState == FocusState.Unfocused) caretTimer.Stop(); else caretTimer.Start(); Draw(); }
    private void OnSelectionChanged(object sender, RoutedEventArgs e) => Draw();
    private void Draw()
    {
        if (Cells is null || Input is null) return;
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

