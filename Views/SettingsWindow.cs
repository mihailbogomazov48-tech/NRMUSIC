using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace NRMusic.Views;

public sealed class SettingsWindow : Window
{
    public SettingsWindow(Action<string, bool, bool, double, double, string> apply)
    {
        Title = "Настройки NRMusic";
        Width = 600; Height = 560; MinWidth = 440; MinHeight = 400;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var theme = new ComboBox { ItemsSource = new[] { "Dark", "Light" }, SelectedItem = "Dark", MinWidth = 160 };
        var snow = new ComboBox { ItemsSource = new[] { "Выкл", "После 5 минут", "Всегда" }, SelectedItem = "После 5 минут", MinWidth = 160 };
        var animations = new CheckBox { Content = "Анимации интерфейса", IsChecked = true };
        var compact = new CheckBox { Content = "Компактный список треков", IsChecked = false };
        var font = new Slider { Minimum = 14, Maximum = 34, Value = 22, MinWidth = 240 };
        var opacity = new Slider { Minimum = 0.5, Maximum = 1, Value = 0.96, MinWidth = 240 };
        var background = new TextBox { Watermark = "Путь к изображению фона (необязательно)" };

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
        var save = new Button { Content = "Сохранить", HorizontalAlignment = HorizontalAlignment.Right, MinWidth = 120 };
        save.Click += (_, _) =>
        {
            apply(theme.SelectedItem?.ToString() ?? "Dark", animations.IsChecked == true,
                compact.IsChecked == true, font.Value, opacity.Value, background.Text ?? "");
            Close();
        };
        content.Children.Add(save);
        Content = new ScrollViewer { Content = content };
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
    }

    private static Grid Row(string label, Control control)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 12 };
        grid.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
        Grid.SetColumn(control, 1); grid.Children.Add(control);
        return grid;
    }
}
