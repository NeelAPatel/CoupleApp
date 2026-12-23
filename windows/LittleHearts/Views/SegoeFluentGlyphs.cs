using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace LittleHearts.Views;

public static class SegoeFluentGlyphs
{
    public const string Settings = "\uE713";
    public const string Search = "\uE721";
    public const string Send = "\uE724";
    public const string Back = "\uE72B";
    public const string Forward = "\uE72A";
    public const string Refresh = "\uE72C";
    public const string Edit = "\uE70F";
    public const string Cancel = "\uE711";
    public const string Check = "\uE73E";
    public const string NewWindow = "\uE78B";
    public const string Megaphone = "\uE789";
    public const string Color = "\uE771";
    public const string Warning = "\uE7BA";
    public const string Error = "\uE783";
    public const string Copy = "\uE8C8";
    public const string DockBottom = "\uE90E";
    public const string Clock = "\uE917";
    public const string HeartOutline = "\uEB51";
    public const string Link = "\uE71B";

    public static FontIcon Create(string glyph, double size)
    {
        return new FontIcon
        {
            Glyph = glyph,
            FontSize = size,
            FontFamily = (FontFamily)Application.Current.Resources["SymbolThemeFontFamily"]
        };
    }
}
