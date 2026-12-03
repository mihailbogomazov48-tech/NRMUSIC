using System;
using System.IO;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace NRMusic.Views;

public sealed class LyricsFileWindow : Window
{
    public LyricsFileWindow()
    {
        Title = "Синхронный текст";
        Width = 700;
        Height = 520;
        MinWidth = 440;
        MinHeight = 300;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var search = new TextBox { Watermark = "Путь к .lrc-файлу или текст" };
        var open = new Button { Content = "Открыть .lrc", HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right };
        var text = new TextBox { AcceptsReturn = true, TextWrapping = Avalonia.Media.TextWrapping.Wrap, FontSize = 18 };

        open.Click += async (_, _) =>
        {
            var provider = StorageProvider;
            if (provider is null) return;
            var files = await provider.OpenFilePickerAsync(new Avalonia.Platform.Storage.FilePickerOpenOptions
            {
                Title = "Выберите синхронный текст",
                FileTypeFilter = new[] { new Avalonia.Platform.Storage.FilePickerFileType("LRC") { Patterns = new[] { "*.lrc" } } }
            });
            var path = files.FirstOrDefault()?.TryGetLocalPath();
            if (path is not null && File.Exists(path))
            {
                search.Text = path;
                text.Text = File.ReadAllText(path);
            }
        };

        var panel = new DockPanel { Margin = new Avalonia.Thickness(20) };
        DockPanel.SetDock(open, Dock.Top);
        DockPanel.SetDock(search, Dock.Top);
        panel.Children.Add(open);
        panel.Children.Add(search);
        panel.Children.Add(text);
        Content = panel;
    }
}
