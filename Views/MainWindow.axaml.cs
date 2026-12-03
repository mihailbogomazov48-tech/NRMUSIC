using System;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using NRMusic.Controls;
using NRMusic.Services;
using NRMusic.ViewModels;

namespace NRMusic.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm = new();
    private readonly DynamicAccent _accent;
    private readonly ListeningStats _stats = new();
    private readonly DispatcherTimer _listeningTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly SnowfallOverlay _snow = new();
    private readonly MediaKeysService _mediaKeys;
    private TrackViewModel? _lastRecordedTrack;
    private int _continuousListeningSeconds;
    private bool _snowUnlocked;

    public MainWindow()
    {
        InitializeComponent();
        _accent = new DynamicAccent(this);
        _vm.PickImage = async () =>
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            { Title = "Выберите изображение", FileTypeFilter = new[] { FilePickerFileTypes.ImageAll } });
            return files.FirstOrDefault()?.TryGetLocalPath();
        };
        _vm.PickFolder = async () =>
        {
            var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = "Папка с музыкой" });
            return folders.FirstOrDefault()?.TryGetLocalPath();
        };
        _vm.RestoreQueueAndHistory();
        _vm.PropertyChanged += OnVmChanged;
        ActualThemeVariantChanged += (_, _) => UpdateAccent();
        DataContext = _vm;
        _mediaKeys = new MediaKeysService(this,
            () => _vm.PlayPauseCommand.Execute(null),
            () => _vm.NextCommand.Execute(null),
            () => _vm.PreviousCommand.Execute(null));
        Closing += (_, _) =>
        {
            _listeningTimer.Stop();
            _mediaKeys.Dispose();
            _stats.Save();
            _vm.Shutdown();
        };
        if (Content is Grid root)
        {
            Grid.SetRowSpan(_snow, 2); Grid.SetColumnSpan(_snow, 2); Panel.SetZIndex(_snow, 20); root.Children.Add(_snow);
            AddQuickActions(root);
        }
        _listeningTimer.Tick += (_, _) => RecordListeningSecond();
        _listeningTimer.Start();
        KeyDown += OnKeyDown;
        UpdateAccent();
    }

    private void AddQuickActions(Grid root)
    {
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 14, 28, 0) };
        var queue = new Button { Content = "Очередь", MinHeight = 32 };
        queue.Click += (_, _) => new QueueWindow(_vm).Show(this);
        var recent = new Button { Content = "Недавние", MinHeight = 32 };
        recent.Click += (_, _) => new RecentWindow(_vm).Show(this);
        var lyrics = new Button { Content = "Большой текст", MinHeight = 32 };
        lyrics.Click += (_, _) =>
        {
            if (_vm.CurrentTrack is null) return;
            var window = new LyricsWindow(_vm.CurrentTrack.Title, _vm.CurrentTrack.Artist, _vm.Lyrics);
            window.Show(this);
        };
        var settings = new Button { Content = "Настройки", MinHeight = 32 };
        settings.Click += (_, _) => OpenSettings();
        bar.Children.Add(queue); bar.Children.Add(recent); bar.Children.Add(lyrics); bar.Children.Add(settings);
        Panel.SetZIndex(bar, 25); root.Children.Add(bar);
    }

    private void OpenSettings()
    {
        var prefs = PreferencesService.Load();
        var window = new SettingsWindow((theme, animations, compact, font, opacity, background) =>
        {
            prefs.Theme = theme;
            prefs.AnimationsEnabled = animations;
            prefs.CompactTracks = compact;
            prefs.LyricsFontSize = font;
            prefs.LyricsOpacity = opacity;
            prefs.BackgroundImage = background;
            PreferencesService.Save(prefs);
            RequestedThemeVariant = theme == "Light" ? Avalonia.Styling.ThemeVariant.Light : Avalonia.Styling.ThemeVariant.Dark;
            StatusText("Настройки сохранены. Параметры темы, размера текста и прозрачности готовы для дальнейшего оформления.");
        });
        window.ShowDialog(this);
    }

    private void StatusText(string message) => _vm.SetExternalStatus(message);

    private void OnVmChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.AccentSource)) UpdateAccent();
        if (e.PropertyName == nameof(MainViewModel.CurrentTrack) && _vm.CurrentTrack is { } track && !ReferenceEquals(track, _lastRecordedTrack))
        {
            _lastRecordedTrack = track;
            _stats.TrackStarted(track);
            _vm.RecordTrackStarted(track);
        }
        if (e.PropertyName == nameof(MainViewModel.IsPlaying) && !_vm.IsPlaying) _continuousListeningSeconds = 0;
    }

    private void RecordListeningSecond()
    {
        if (!_vm.IsPlaying || _vm.CurrentTrack is not { } track) { _continuousListeningSeconds = 0; return; }
        _stats.AddListeningSecond(track);
        _continuousListeningSeconds++;
        if (_continuousListeningSeconds >= 300 && !_snowUnlocked)
        {
            _snowUnlocked = true;
            _snow.IsSnowing = true;
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.S || !e.KeyModifiers.HasFlag(KeyModifiers.Control) || !e.KeyModifiers.HasFlag(KeyModifiers.Shift)) return;
        new ListeningStatsWindow(_stats) { DataContext = DataContext }.ShowDialog(this);
        e.Handled = true;
    }

    private void UpdateAccent() => _accent.Apply(_vm.AccentSource);
}
