using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using NRMusic.ViewModels;

namespace NRMusic.Services;

/// <summary>Local listening statistics; no account or network connection is required.</summary>
public sealed class ListeningStats
{
    private readonly string _file = Path.Combine(Storage.Root, "listening-stats.json");
    private readonly Dictionary<string, ListeningTrackStat> _tracks = new(StringComparer.OrdinalIgnoreCase);
    private int _secondsSinceSave;

    public ListeningStats()
    {
        try
        {
            if (!File.Exists(_file)) return;
            var saved = JsonSerializer.Deserialize<List<ListeningTrackStat>>(File.ReadAllText(_file));
            foreach (var item in saved ?? new())
                if (!string.IsNullOrWhiteSpace(item.Path)) _tracks[item.Path] = item;
        }
        catch (Exception) { }
    }

    public void TrackStarted(TrackViewModel track)
    {
        if (!_tracks.TryGetValue(track.FilePath, out var item))
            _tracks[track.FilePath] = item = new ListeningTrackStat
            {
                Path = track.FilePath,
                Title = track.Title,
                Artist = track.Artist
            };
        item.Title = track.Title;
        item.Artist = track.Artist;
        item.Plays++;
        Save();
    }

    public void AddListeningSecond(TrackViewModel track)
    {
        if (!_tracks.TryGetValue(track.FilePath, out var item))
            _tracks[track.FilePath] = item = new ListeningTrackStat
            {
                Path = track.FilePath,
                Title = track.Title,
                Artist = track.Artist
            };
        item.Seconds++;
        _secondsSinceSave++;
        if (_secondsSinceSave >= 10) Save();
    }

    public TimeSpan TotalListening => TimeSpan.FromSeconds(_tracks.Values.Sum(x => x.Seconds));
    public IReadOnlyList<ListeningTrackStat> MostPlayed => _tracks.Values
        .OrderByDescending(x => x.Seconds).ThenByDescending(x => x.Plays).Take(20).ToList();

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Storage.Root);
            var temp = _file + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(_tracks.Values, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temp, _file, true);
            _secondsSinceSave = 0;
        }
        catch (Exception) { }
    }
}

public sealed class ListeningTrackStat
{
    public string Path { get; set; } = "";
    public string Title { get; set; } = "";
    public string Artist { get; set; } = "";
    public long Seconds { get; set; }
    public int Plays { get; set; }
}
