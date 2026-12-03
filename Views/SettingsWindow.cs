using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace NRMusic.Views;

public sealed class SettingsWindow : Window
{
    public SettingsWindow(Action<string, bool, bool, double, double, string> apply)
    {
        Title = "Настройки NRMusic";
        Width = 620;
        Height = 620;
        MinWidth = 460;
        MinHeight = 420;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var theme = new ComboBox { ItemsSource = new[] { "Dark", "Light", "System" }, SelectedItem = "Dark", MinWidth = 180 };
        var snow = new ComboBox { ItemsSource = new[] { "Выкл", "После 5 минут", "Всегда" }, SelectedItem = "После 5 минут", MinWidth = 180 };
        var animations = new CheckBox { Content = "Анимации интерфейса", IsChecked = true };
        var compact = new CheckBox { Content = "Компактные треки", IsChecked = false };
        var lyricFont = new Slider { Minimum = 14, Maximum = 34, Value = 22, MinWidth = 260 };
        var opacity = new Slider { Minimum = 0.5, Maximum = 1, Value = 0.96, MinWidth = 260 };
        var background = new TextBox { Watermark = "Путь к изображению фона", MinWidth = 360 };

        var stack = new StackPanel { Margin = new Thickness(24), Spacing = 12 };
        stack.Children.Add(new TextBlock { Text = "Настройки интерфейса", FontSize = 26, FontWeight = FontWeight.SemiBold });
        stack.Children.Add(Row("Тема", theme));
        stack.Children.Add(Row("Снег", snow));
        stack.Children.Add(animations);
        stack.Children.Add(compact);
        stack.Children.Add(Row("Размер текста lyrics", lyricFont));
        stack.Children.Add(Row("Прозрачность lyrics", opacity));
        stack.Children.Add(new TextBlock { Text = "Фон приложения" });
        stack.Children.Add(background);

        var save = new Button { Content = "Сохранить", HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right, MinWidth = 120 };
        save.Click += (_, _) =>
        {
            apply(theme.SelectedItem?.ToString() ?? "Dark", animations.IsChecked == true,
                  compact.IsChecked == true, lyricFont.Value, opacity.Value, background.Text ?? "");
            Close();
        };
        stack.Children.Add(save);
        Content = new ScrollViewer { Content = stack };
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };
    }

    private static Grid Row(string label, Control control)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 12 };
        grid.Children.Add(new TextBlock { Text = label, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center });
        Grid.SetColumn(control, 1);
        grid.Children.Add(control);
        return grid;
    }
}
