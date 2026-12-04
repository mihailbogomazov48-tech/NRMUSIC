using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace NRMusic.Services;

public sealed record JamendoTrack(string Id, string Title, string Artist, string License, string DownloadUrl);

/// Creative Commons треки с Jamendo. Нужен client_id с devportal.jamendo.com (задаётся в настройках).
public static class JamendoService
{
    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("NRMusic/0.5");
        return client;
    }

    public static async Task<List<JamendoTrack>> SearchAsync(string text, string clientId)
    {
        var results = new List<JamendoTrack>();
        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(text)) return results;

        var url = "https://api.jamendo.com/v3.0/tracks/?client_id=" + Uri.EscapeDataString(clientId.Trim())
                  + "&format=json&limit=20&audioformat=mp32&search=" + Uri.EscapeDataString(text.Trim());
        using var doc = JsonDocument.Parse(await Http.GetStringAsync(url));
        if (!doc.RootElement.TryGetProperty("results", out var items)) return results;

        foreach (var item in items.EnumerateArray())
        {
            // Скачивание разрешено не для всех треков: берём только те, где audiodownload_allowed = true.
            if (!item.TryGetProperty("audiodownload_allowed", out var allowed) || allowed.ValueKind != JsonValueKind.True) continue;
            var download = Str(item, "audiodownload");
            if (!download.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) continue;
            results.Add(new JamendoTrack(Str(item, "id"), Str(item, "name"), Str(item, "artist_name"), Str(item, "license_ccurl"), download));
        }
        return results;
    }

    public static async Task<TrackData> DownloadAsync(JamendoTrack track, IProgress<string> progress)
    {
        progress.Report("Скачиваю с Jamendo…");
        var folder = Path.Combine(DownloadService.MusicFolder, "Jamendo");
        Directory.CreateDirectory(folder);
        var target = Path.Combine(folder, $"{Safe(track.Id)} - {Safe(track.Artist)} - {Safe(track.Title)}.mp3");
        if (!File.Exists(target)) await DownloadService.SaveFileAsync(track.DownloadUrl, target);

        var data = TagReader.Read(target);
        if (data.Artist == LyricsService.Unknown && track.Artist.Length > 0) data.Artist = track.Artist;
        await File.WriteAllTextAsync(target + ".license.txt",
            $"{track.Title}\n{track.Artist}\n{track.License}\nhttps://www.jamendo.com/track/{track.Id}\n");
        return data;
    }

    private static string Str(JsonElement e, string name)
    {
        if (!e.TryGetProperty(name, out var v)) return "";
        return v.ValueKind switch
        {
            JsonValueKind.String => v.GetString() ?? "",
            JsonValueKind.Number => v.GetRawText(),
            _ => ""
        };
    }

    private static string Safe(string name)
    {
        var invalid = Path.GetInvalidFileNameChars().Concat(new[] { ':', '?', '*', '"', '<', '>', '|' }).ToHashSet();
        var clean = new string(name.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim('.', ' ');
        return clean.Length > 0 ? clean : "track";
    }
}
