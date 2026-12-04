using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using NRMusic.ViewModels;

namespace NRMusic.Services;

/// Простой JSON-формат экспорта/импорта плейлистов.
public static class PlaylistIoService
{
    public sealed record TrackEntry(string FilePath, string Title, string Artist, double Seconds);
    public sealed record PlaylistExport(string Name, List<TrackEntry> Tracks);

    public static void ExportPlaylist(PlaylistViewModel playlist, string path)
    {
        var entries = new List<TrackEntry>();
        foreach (var t in playlist.Tracks)
            entries.Add(new TrackEntry(t.FilePath, t.Title, t.Artist, t.Duration.TotalSeconds));
        var export = new PlaylistExport(playlist.Name, entries);
        var json = JsonSerializer.Serialize(export, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(path, json);
    }

    /// Импортирует плейлист и добавляет его во ViewModel через FindOrCreateTrack.
    public static void ImportPlaylist(string path, MainViewModel vm)
    {
        try
        {
            var json = File.ReadAllText(path);
            var export = JsonSerializer.Deserialize<PlaylistExport>(json);
            if (export is null) return;

            var playlist = new PlaylistViewModel(export.Name);
            foreach (var entry in export.Tracks)
            {
                var track = vm.FindOrCreateTrack(entry.FilePath, entry.Title, entry.Artist, entry.Seconds);
                if (!playlist.Tracks.Contains(track))
                    playlist.Tracks.Add(track);
            }
            vm.AddPlaylist(playlist);
        }
        catch (Exception)
        {
            // Импорт не критичен — игнорируем ошибку
        }
    }
}
