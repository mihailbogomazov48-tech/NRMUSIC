using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using NRMusic.ViewModels;

namespace NRMusic.Services;

/// <summary>Persisted, local playback queue and last-position history.</summary>
public sealed class QueueHistoryService
{
    private readonly string _queueFile = Path.Combine(Storage.Root, "queue.json");
    private readonly string _historyFile = Path.Combine(Storage.Root, "recent.json");

    public List<string> LoadQueue() => LoadPaths(_queueFile);
    public List<string> LoadHistory() => LoadPaths(_historyFile);

    public void SaveQueue(IEnumerable<TrackViewModel> tracks)
    {
        SavePaths(_queueFile, tracks.Select(t => t.FilePath));
    }

    public void AddHistory(TrackViewModel track)
    {
        var recent = LoadPaths(_historyFile)
            .Where(path => !string.Equals(path, track.FilePath, StringComparison.OrdinalIgnoreCase))
            .Take(49).ToList();
        recent.Insert(0, track.FilePath);
        SavePaths(_historyFile, recent);
    }

    private static List<string> LoadPaths(string file)
    {
        try
        {
            if (!File.Exists(file)) return new();
            return JsonSerializer.Deserialize<List<string>>(File.ReadAllText(file)) ?? new();
        }
        catch (Exception) { return new(); }
    }

    private static void SavePaths(string file, IEnumerable<string> paths)
    {
        try
        {
            Directory.CreateDirectory(Storage.Root);
            var temp = file + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(paths.Where(File.Exists).Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
                new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temp, file, true);
        }
        catch (Exception) { }
    }
}
