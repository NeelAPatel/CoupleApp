using LittleHearts.Core;
using Microsoft.UI.Xaml.Controls;

namespace LittleHearts.Views;

internal static class NameInput
{
    public static void Configure(TextBox textBox) => textBox.BeforeTextChanging += (_, args) => args.Cancel = !Crypto.NameWithinLimits(args.NewText);
}
