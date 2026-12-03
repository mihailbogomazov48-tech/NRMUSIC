using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using NRMusic.ViewModels;

namespace NRMusic.Views;

public sealed class QueueWindow : Window
{
    public QueueWindow(MainViewModel vm)
    {
        Title = "Очередь воспроизведения";
        Width = 560; Height = 620; MinWidth = 400; MinHeight = 320;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var list = new ListBox { ItemsSource = vm.QueueItems, Margin = new Thickness(12) };
        list.ItemTemplate = new FuncDataTemplate<QueueItemViewModel>((item, _) =>
        {
            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), ColumnSpacing = 8, Margin = new Thickness(4) };
            var text = new StackPanel();
            text.Children.Add(new TextBlock { Text = item.Title, FontWeight = FontWeight.SemiBold });
            text.Children.Add(new TextBlock { Text = item.Artist + " · " + item.DurationText, Opacity = 0.7 });
            var play = new Button { Content = "Играть", Command = item.PlayCommand };
            var remove = new Button { Content = "Убрать", Command = item.RemoveCommand };
            Grid.SetColumn(play, 1); Grid.SetColumn(remove, 2);
            grid.Children.Add(text); grid.Children.Add(play); grid.Children.Add(remove);
            return grid;
        }, true);
        var clear = new Button { Content = "Очистить очередь", Command = vm.ClearQueueCommand, Margin = new Thickness(12), HorizontalAlignment = HorizontalAlignment.Right };
        var panel = new DockPanel(); DockPanel.SetDock(clear, Dock.Bottom); panel.Children.Add(clear); panel.Children.Add(list); Content = panel;
    }
}

public sealed class RecentWindow : Window
{
    public RecentWindow(MainViewModel vm)
    {
        Title = "Недавно слушали";
        Width = 560; Height = 620; MinWidth = 400; MinHeight = 320;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        vm.RefreshRecent();
        var list = new ListBox { ItemsSource = vm.RecentTracks, Margin = new Thickness(12) };
        list.ItemTemplate = new FuncDataTemplate<TrackViewModel>((track, _) =>
        {
            var button = new Button
            {
                Content = $"{track.Title} — {track.Artist}",
                Command = track.PlayCommand,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(2)
            };
            return button;
        }, true);
        Content = list;
    }
}
