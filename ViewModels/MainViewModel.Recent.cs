using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using Avalonia.Controls;

namespace NRMusic.ViewModels;

public sealed partial class MainViewModel
{
    public ObservableCollection<TrackViewModel> RecentTracks { get; } = new();

    private ICommand? _showRecent;
    public bool ShowRecent { get => _showRecentPanel; private set => Set(ref _showRecentPanel, value); }
    private bool _showRecentPanel;
    public ICommand ToggleRecentCommand => _showRecent ??= new RelayCommand(() =>
    {
        ShowRecent = !ShowRecent;
        if (ShowRecent) RefreshRecent();
    });

    public void RefreshRecent()
    {
        RecentTracks.Clear();
        foreach (var path in _queueHistory.LoadHistory())
        {
            var track = _library.FirstOrDefault(t => string.Equals(t.FilePath, path, StringComparison.OrdinalIgnoreCase));
            if (track is not null) RecentTracks.Add(track);
        }
    }

    partial void TrackStartedForHistory(TrackViewModel track)
    {
        _queueHistory.AddHistory(track);
    }
}
