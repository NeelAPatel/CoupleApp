using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace LittleHearts.Views;

public sealed partial class CodeEntry : UserControl
{
    public string Text => Input.Text;
    public CodeEntry()
    {
        InitializeComponent();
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
        if (old != clean) { var pos = Math.Min(Input.SelectionStart, clean.Length); Input.Text = clean; Input.SelectionStart = pos; }
        Draw();
    }
    private void OnFocusChanged(object sender, RoutedEventArgs e) => Draw();
    private void OnSelectionChanged(object sender, RoutedEventArgs e) => Draw();
    private void Draw()
    {
        if (Cells is null || Input is null) return;
        for (var i = 0; i < Cells.Children.Count; i++)
        {
            var cell = (Border)Cells.Children[i];
            var active = Input.FocusState != FocusState.Unfocused && i == Math.Min(Input.SelectionStart, 5);
            ((TextBlock)cell.Child).Text = i < Input.Text.Length ? Input.Text[i].ToString() : active ? "|" : "";
            cell.BorderBrush = (Brush)Application.Current.Resources[active ? "AccentFillColorDefaultBrush" : "TextControlBorderBrush"];
            cell.BorderThickness = new Thickness(Input.FocusState != FocusState.Unfocused && i == Math.Min(Input.SelectionStart, 5) ? 2 : 1);
        }
    }
}

