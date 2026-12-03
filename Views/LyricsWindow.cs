using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace NRMusic.Views;

public sealed class LyricsWindow : Window
{
    private readonly TextBlock _artist;
    private readonly TextBlock _title;
    private readonly TextBox _text;

    public LyricsWindow(string title, string artist, string lyrics)
    {
        Title = "Текст — " + title;
        Width = 760;
        Height = 620;
        MinWidth = 480;
        MinHeight = 360;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        _artist = new TextBlock { Text = artist, FontSize = 16, Opacity = 0.68 };
        _title = new TextBlock { Text = title, FontSize = 28, FontWeight = Avalonia.Media.FontWeight.SemiBold };
        _text = new TextBox
        {
            Text = lyrics,
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = Avalonia.Media.TextWrapping.Wrap,
            FontSize = 22,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch,
            Margin = new Thickness(0, 16, 0, 0)
        };

        var close = new Button { Content = "Закрыть", HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right, MinWidth = 100 };
        close.Click += (_, _) => Close();

        var content = new DockPanel { Margin = new Thickness(24) };
        var header = new StackPanel { Spacing = 4 };
        header.Children.Add(_title);
        header.Children.Add(_artist);
        DockPanel.SetDock(header, Dock.Top);
        DockPanel.SetDock(close, Dock.Bottom);
        content.Children.Add(header);
        content.Children.Add(close);
        content.Children.Add(_text);
        Content = content;

        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) Close();
        };
    }

    public void Update(string title, string artist, string lyrics)
    {
        _title.Text = title;
        _artist.Text = artist;
        _text.Text = lyrics;
        Title = "Текст — " + title;
    }
}
