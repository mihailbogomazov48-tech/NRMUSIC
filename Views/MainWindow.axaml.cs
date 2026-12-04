using System;
using System.ComponentModel;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using NRMusic.Controls;
using NRMusic.Services;
using NRMusic.ViewModels;

namespace NRMusic.Views;

public partial class MainWindow : Window
{
    private static readonly FilePickerFileType JsonFileType = new("JSON playlist") { Patterns = new[] { "*.json" } };
    private readonly MainViewModel _vm = new();
    private readonly DynamicAccent _accent;
    private readonly ListeningStats _stats = new();
    private readonly DispatcherTimer _listeningTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly SnowfallOverlay _snow = new();
    private readonly MediaKeysService _mediaKeys;
    private readonly AppPreferences _preferences;
    private TrackViewModel? _lastRecordedTrack;
    private int _continuousListeningSeconds;
    private bool _snowUnlocked;

    public MainWindow()
    {
        InitializeComponent();
        _accent = new DynamicAccent(this);
        _preferences = PreferencesService.Load();
        _vm.JamendoClientId = _preferences.JamendoClientId;
        RequestedThemeVariant = _preferences.Theme == "Light" ? Avalonia.Styling.ThemeVariant.Light : Avalonia.Styling.ThemeVariant.Dark;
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
        _vm.SavePlaylistFile = async () =>
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            { Title = "Сохранить плейлист", SuggestedFileName = "playlist.json", FileTypeChoices = new[] { JsonFileType } });
            return file?.TryGetLocalPath();
        };
        _vm.OpenPlaylistFile = async () =>
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            { Title = "Открыть плейлист", AllowMultiple = false, FileTypeFilter = new[] { JsonFileType } });
            return files.FirstOrDefault()?.TryGetLocalPath();
        };
        _vm.RestoreQueueAndHistory();
        _vm.PropertyChanged += OnVmChanged;
        ActualThemeVariantChanged += (_, _) => UpdateAccent();
        DataContext = _vm;
        // Плавное появление главных панелей после открытия окна
        Opened += (_, _) => { LeftPanel.Classes.Add("loaded"); CenterPanel.Classes.Add("loaded"); };
        _mediaKeys = new MediaKeysService(this,
            () => _vm.PlayPauseCommand.Execute(null),
            () => _vm.NextCommand.Execute(null),
            () => _vm.PreviousCommand.Execute(null));
        Closing += (_, _) =>
        {
            _listeningTimer.Stop(); _mediaKeys.Dispose(); _stats.Save(); _vm.Shutdown();
        };
        if (Content is Grid root)
        {
            Grid.SetRowSpan(_snow, 2); Grid.SetColumnSpan(_snow, 2); _snow.SetValue(Panel.ZIndexProperty, 20); root.Children.Add(_snow);
        }
        _listeningTimer.Tick += (_, _) => RecordListeningSecond();
        _listeningTimer.Start();
        // Tunnel: горячие клавиши перехватываются до ListBox (иначе стрелки съедает список)
        AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        UpdateAccent();
    }

    private void OnSortChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is not ComboBox sortBox || sortBox.SelectedIndex < 0) return;
        _vm.TrackSortMode = (SortMode)sortBox.SelectedIndex;
    }

    private void OnSettingsClick(object? sender, RoutedEventArgs e) => ShowSettingsTab();
    private void OnSettingsTabClick(object? sender, RoutedEventArgs e) => ShowSettingsTab();
    private void OnStatsTabClick(object? sender, RoutedEventArgs e) => ShowStatsTab();
    private void OnLyricsTabClick(object? sender, RoutedEventArgs e) => ShowLyricsTab();
    private void OnBigLyricsClick(object? sender, RoutedEventArgs e) => ShowLyricsTab();

    private void ShowLyricsTab()
    {
        if (_vm.CurrentTrack is null) return;
        LyricsHost.Content = new LyricsWindow(_vm.CurrentTrack.Title, _vm.CurrentTrack.Artist, _vm.Lyrics);
        _vm.ShowTab(CenterTabKind.Lyrics);
    }

    private void ShowStatsTab()
    {
        StatsHost.Content = new ListeningStatsWindow(_stats);
        _vm.ShowTab(CenterTabKind.Stats);
    }

    private void ShowSettingsTab()
    {
        SettingsHost.Content = new SettingsWindow(_preferences, (theme, snow, animations, compact, font, opacity, background, jamendoId) =>
        {
            _preferences.JamendoClientId = jamendoId;
            _vm.JamendoClientId = jamendoId;
            _preferences.Theme = theme;
            _preferences.SnowMode = snow;
            _preferences.AnimationsEnabled = animations;
            _preferences.CompactTracks = compact;
            _preferences.LyricsFontSize = font;
            _preferences.LyricsOpacity = opacity;
            _preferences.BackgroundImage = background;
            PreferencesService.Save(_preferences);
            RequestedThemeVariant = theme == "Light" ? Avalonia.Styling.ThemeVariant.Light : Avalonia.Styling.ThemeVariant.Dark;
            if (snow == "Off") { _snowUnlocked = false; _snow.IsSnowing = false; }
            else if (snow == "Always") { _snowUnlocked = true; _snow.IsSnowing = true; }
            StatusText("Настройки сохранены.");
            _vm.ShowTab(CenterTabKind.Tracks);
        });
        _vm.ShowTab(CenterTabKind.Settings);
    }

    private void StatusText(string message) => _vm.SetExternalStatus(message);

    private void OnVmChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.AccentSource)) UpdateAccent();
        if (e.PropertyName == nameof(MainViewModel.CurrentTrack) && _vm.CurrentTrack is { } track && !ReferenceEquals(track, _lastRecordedTrack))
        {
            _lastRecordedTrack = track; _stats.TrackStarted(track); _vm.RecordTrackStarted(track);
        }
        if (e.PropertyName == nameof(MainViewModel.IsPlaying) && !_vm.IsPlaying) _continuousListeningSeconds = 0;
    }

    private void RecordListeningSecond()
    {
        if (!_vm.IsPlaying || _vm.CurrentTrack is not { } track) { _continuousListeningSeconds = 0; return; }
        _stats.AddListeningSecond(track);
        _continuousListeningSeconds++;
        if (_continuousListeningSeconds >= 300 && !_snowUnlocked && _preferences.SnowMode != "Off")
        {
            _snowUnlocked = true;
            _snow.IsSnowing = true;
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        // Ctrl+Shift+S — статистика
        if (e.Key == Key.S && e.KeyModifiers.HasFlag(KeyModifiers.Control) && e.KeyModifiers.HasFlag(KeyModifiers.Shift))
        {
            ShowStatsTab();
            e.Handled = true;
            return;
        }

        // Горячие клавиши плеера не работают, когда фокус в поле ввода
        if (e.Source is TextBox or ComboBox) return;

        switch (e.Key)
        {
            case Key.Space:
                _vm.PlayPauseCommand.Execute(null);
                break;
            case Key.Left:
                _vm.SeekBackwardCommand.Execute(null);
                break;
            case Key.Right:
                _vm.SeekForwardCommand.Execute(null);
                break;
            case Key.Up:
                _vm.VolumeUpCommand.Execute(null);
                break;
            case Key.Down:
                _vm.VolumeDownCommand.Execute(null);
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    private void UpdateAccent() => _accent.Apply(_vm.AccentSource);
}
