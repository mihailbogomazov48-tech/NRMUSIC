using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace NRMusic.Views;

/// Большой текст песни во вкладке главного окна (раньше — отдельное окно).
public sealed class LyricsWindow : UserControl
{
    public LyricsWindow(string title, string artist, string lyrics)
    {
        var header = new StackPanel { Spacing = 4 };
        header.Children.Add(new TextBlock { Text = title, FontSize = 28, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap });
        header.Children.Add(new TextBlock { Text = artist, FontSize = 16, Opacity = 0.68 });

        var text = new TextBox
        {
            Text = lyrics,
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            FontSize = 22,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Margin = new Thickness(0, 16, 0, 0)
        };

        var content = new DockPanel { Margin = new Thickness(24) };
        DockPanel.SetDock(header, Dock.Top);
        content.Children.Add(header);
        content.Children.Add(text);
        Content = content;
    }
}
