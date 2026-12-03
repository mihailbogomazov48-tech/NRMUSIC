using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;

namespace NRMusic.ViewModels;

public sealed partial class MainViewModel
{
    public ObservableCollection<TrackViewModel> RecentTracks { get; } = new();

    public void RefreshRecent()
    {
        RecentTracks.Clear();
        foreach (var path in _queueHistory.LoadHistory())
        {
            var track = _library.FirstOrDefault(t => string.Equals(t.FilePath, path, StringComparison.OrdinalIgnoreCase));
            if (track is not null) RecentTracks.Add(track);
        }
    }
}
