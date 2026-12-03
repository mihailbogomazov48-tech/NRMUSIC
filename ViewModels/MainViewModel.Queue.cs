using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;

namespace NRMusic.ViewModels;

public sealed class QueueItemViewModel : ObservableObject
{
    public QueueItemViewModel(TrackViewModel track, Action<TrackViewModel> remove, Action<TrackViewModel> play)
    {
        Track = track;
        RemoveCommand = new RelayCommand(() => remove(track));
        PlayCommand = new RelayCommand(() => play(track));
    }

    public TrackViewModel Track { get; }
    public string Title => Track.Title;
    public string Artist => Track.Artist;
    public string DurationText => Track.DurationText;
    public ICommand RemoveCommand { get; }
    public ICommand PlayCommand { get; }
}

public sealed partial class MainViewModel
{
    private readonly QueueHistoryService _queueHistory = new();

    public ObservableCollection<QueueItemViewModel> QueueItems { get; } = new();

    private ICommand? _clearQueue, _toggleQueue;
    private bool _showQueue;
    public bool ShowQueue
    {
        get => _showQueue;
        private set { if (Set(ref _showQueue, value)) { if (value) { ShowLyrics = false; ShowDownloads = false; } } }
    }
    public ICommand ToggleQueueCommand => _toggleQueue ??= new RelayCommand(() => ShowQueue = !ShowQueue);
    public ICommand ClearQueueCommand => _clearQueue ??= new RelayCommand(() =>
    {
        QueueItems.Clear();
        _queue.Clear();
        _queueHistory.SaveQueue(Array.Empty<TrackViewModel>());
    });

    private void SyncQueueView()
    {
        QueueItems.Clear();
        foreach (var track in _queue)
        {
            var captured = track;
            QueueItems.Add(new QueueItemViewModel(track,
                item => RemoveFromQueue(item),
                item => Start(item, keepQueue: true)));
        }
    }

    public void AddToQueue(TrackViewModel track)
    {
        if (track is null) return;
        if (_queue.Count == 0) _queue = VisibleTracks.ToList();
        if (!_queue.Contains(track)) _queue.Add(track);
        SyncQueueView();
        _queueHistory.SaveQueue(_queue);
        Status = $"Добавлено в очередь: {track.Title}";
    }

    private void RemoveFromQueue(TrackViewModel track)
    {
        _queue.Remove(track);
        SyncQueueView();
        _queueHistory.SaveQueue(_queue);
    }

    private void RestoreQueueAndHistory()
    {
        foreach (var path in _queueHistory.LoadQueue())
        {
            var track = _library.FirstOrDefault(t => string.Equals(t.FilePath, path, StringComparison.OrdinalIgnoreCase));
            if (track is not null) _queue.Add(track);
        }
        SyncQueueView();
    }

    partial void TrackStartedForHistory(TrackViewModel track);
}
