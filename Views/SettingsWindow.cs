using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using NRMusic.Services;

namespace NRMusic.Views;

/// Настройки во вкладке главного окна (раньше — отдельное окно).
public sealed class SettingsWindow : UserControl
{
    public SettingsWindow(AppPreferences preferences, Action<string, string, bool, bool, double, double, string, string> apply)
    {
        var theme = new ComboBox { ItemsSource = new[] { "Dark", "Light" }, SelectedItem = preferences.Theme, MinWidth = 160 };
        var snowValue = preferences.SnowMode switch { "Off" => "Выкл", "Always" => "Всегда", _ => "После 5 минут" };
        var snow = new ComboBox { ItemsSource = new[] { "Выкл", "После 5 минут", "Всегда" }, SelectedItem = snowValue, MinWidth = 160 };
        var animations = new CheckBox { Content = "Анимации интерфейса", IsChecked = preferences.AnimationsEnabled };
        var compact = new CheckBox { Content = "Компактный список треков", IsChecked = preferences.CompactTracks };
        var font = new Slider { Minimum = 14, Maximum = 34, Value = Math.Clamp(preferences.LyricsFontSize, 14, 34), MinWidth = 240 };
        var opacity = new Slider { Minimum = 0.5, Maximum = 1, Value = Math.Clamp(preferences.LyricsOpacity, 0.5, 1), MinWidth = 240 };
        var background = new TextBox { Text = preferences.BackgroundImage, Watermark = "Путь к изображению фона (необязательно)" };
        var jamendo = new TextBox { Text = preferences.JamendoClientId, Watermark = "client_id с devportal.jamendo.com", MaxLength = 64 };

        var content = new StackPanel { Margin = new Thickness(22), Spacing = 12 };
        content.Children.Add(new TextBlock { Text = "Настройки", FontSize = 26, FontWeight = FontWeight.SemiBold });
        content.Children.Add(Row("Тема", theme));
        content.Children.Add(Row("Снег", snow));
        content.Children.Add(animations);
        content.Children.Add(compact);
        content.Children.Add(Row("Размер lyrics", font));
        content.Children.Add(Row("Прозрачность lyrics", opacity));
        content.Children.Add(new TextBlock { Text = "Фоновое изображение (путь)" });
        content.Children.Add(background);
        content.Children.Add(new TextBlock { Text = "Jamendo client_id (поиск музыки на Jamendo)" });
        content.Children.Add(jamendo);
        var save = new Button { Content = "Сохранить", HorizontalAlignment = HorizontalAlignment.Right, MinWidth = 120 };
        save.Click += (_, _) => apply(theme.SelectedItem?.ToString() ?? "Dark", snow.SelectedItem?.ToString() switch
        {
            "Выкл" => "Off", "Всегда" => "Always", _ => "AfterFiveMinutes"
        }, animations.IsChecked == true, compact.IsChecked == true, font.Value, opacity.Value, background.Text ?? "", jamendo.Text?.Trim() ?? "");
        content.Children.Add(save);
        Content = new ScrollViewer { Content = content };
    }

    private static Grid Row(string label, Control control)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 12 };
        grid.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
        Grid.SetColumn(control, 1); grid.Children.Add(control);
        return grid;
    }
}
