using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using NRMusic.Services;

namespace NRMusic.Views;

public sealed class ListeningStatsWindow : Window
{
    public ListeningStatsWindow(ListeningStats stats)
    {
        Title = "Статистика прослушивания — NRMusic";
        Width = 520;
        Height = 560;
        MinWidth = 420;
        MinHeight = 360;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var items = stats.MostPlayed;
        var content = new StackPanel { Margin = new Thickness(24), Spacing = 14 };
        content.Children.Add(new TextBlock
        {
            Text = "Ваша статистика",
            FontSize = 26,
            FontWeight = FontWeight.SemiBold
        });
        content.Children.Add(new TextBlock
        {
            Text = $"Всего прослушано: {Format(stats.TotalListening)}  •  Треков: {items.Count}",
            FontSize = 14,
            TextWrapping = TextWrapping.Wrap
        });
        content.Children.Add(new TextBlock
        {
            Text = "Чаще всего слушали",
            FontSize = 17,
            FontWeight = FontWeight.Medium,
            Margin = new Thickness(0, 8, 0, 0)
        });

        var list = new ListBox { ItemsSource = items, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        list.ItemTemplate = new Avalonia.Controls.Templates.FuncDataTemplate<ListeningTrackStat>((item, _) =>
            new StackPanel
            {
                Margin = new Thickness(8, 6),
                Children =
                {
                    new TextBlock { Text = item.Title, FontWeight = FontWeight.Medium, TextTrimming = TextTrimming.CharacterEllipsis },
                    new TextBlock { Text = $"{item.Artist}  •  {Format(TimeSpan.FromSeconds(item.Seconds))}  •  з��пусков: {item.Plays}", FontSize = 12, Opacity = 0.72 }
                }
            });
        content.Children.Add(list);

        var close = new Button { Content = "Закрыть", HorizontalAlignment = HorizontalAlignment.Right, MinWidth = 100 };
        close.Click += (_, _) => Close();
        content.Children.Add(close);
        Content = content;
    }

    private static string Format(TimeSpan value) => value.TotalHours >= 1
        ? $"{(int)value.TotalHours} ч {value.Minutes} мин"
        : $"{value.Minutes} мин {value.Seconds} сек";
}
