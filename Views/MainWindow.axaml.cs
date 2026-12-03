using System.ComponentModel;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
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
    private readonly DispatcherTimer _listeningTimer = new() { Interval = System.TimeSpan.FromSeconds(1) };
    private readonly SnowfallOverlay _snow = new();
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
            {
                Title = "Выберите изображение",
                FileTypeFilter = new[] { FilePickerFileTypes.ImageAll }
            });
            return files.FirstOrDefault()?.TryGetLocalPath();
        };
        _vm.PickFolder = async () =>
        {
            var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = "Папка с музыкой" });
            return folders.FirstOrDefault()?.TryGetLocalPath();
        };

        _vm.PropertyChanged += OnVmChanged;
        ActualThemeVariantChanged += (_, _) => UpdateAccent();
        DataContext = _vm;
        Closing += (_, _) =>
        {
            _listeningTimer.Stop();
            _stats.Save();
            _vm.Shutdown();
        };

        if (Content is Grid root)
        {
            Grid.SetRowSpan(_snow, 2);
            Grid.SetColumnSpan(_snow, 2);
            Panel.SetZIndex(_snow, 20);
            root.Children.Add(_snow);
        }

        _listeningTimer.Tick += (_, _) => RecordListeningSecond();
        _listeningTimer.Start();
        KeyDown += OnKeyDown;
        UpdateAccent();
    }

    private void OnVmChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.AccentSource)) UpdateAccent();
        if (e.PropertyName == nameof(MainViewModel.CurrentTrack) && _vm.CurrentTrack is { } track && !ReferenceEquals(track, _lastRecordedTrack))
        {
            _lastRecordedTrack = track;
            _stats.TrackStarted(track);
        }
        if (e.PropertyName == nameof(MainViewModel.IsPlaying) && !_vm.IsPlaying)
            _continuousListeningSeconds = 0;
    }

    private void RecordListeningSecond()
    {
        if (!_vm.IsPlaying || _vm.CurrentTrack is not { } track)
        {
            _continuousListeningSeconds = 0;
            return;
        }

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
        var window = new ListeningStatsWindow(_stats) { DataContext = DataContext };
        window.ShowDialog(this);
        e.Handled = true;
    }

    private void UpdateAccent() => _accent.Apply(_vm.AccentSource);
}
