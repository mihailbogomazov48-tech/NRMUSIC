using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace NRMusic.Services;

public record OnlineRelease(string Id, string Title, string Creator, string License);

/// Музыка с лицензией Creative Commons из Internet Archive (archive.org).
public static class DownloadService
{
    private const int MaxFiles = 20;
    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("NRMusic/0.3");
        return client;
    }

    public static string MusicFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Music", "NRMusic");

    public static async Task<List<OnlineRelease>> SearchAsync(string text)
    {
        var words = Regex.Replace(text, @"[^\p{L}\p{Nd}\s]", " ").Trim().ToLowerInvariant();
        if (words.Length == 0) return new();
        var q = $"({words}) AND mediatype:audio AND licenseurl:*creativecommons*";
        var url = "https://archive.org/advancedsearch.php?q=" + Uri.EscapeDataString(q)
                  + "&fl[]=identifier&fl[]=title&fl[]=creator&fl[]=licenseurl&rows=30&output=json";
        using var json = JsonDocument.Parse(await Http.GetStringAsync(url));
        return json.RootElement.GetProperty("response").GetProperty("docs").EnumerateArray()
            .Select(d => new OnlineRelease(Text(d, "identifier"), Text(d, "title"), Text(d, "creator"), Text(d, "licenseurl")))
            .Where(r => r.Id.Length > 0)
            .ToList();
    }

    /// Скачивает MP3 из релиза (не больше 20) и возвращает данные треков.
    public static async Task<List<TrackData>> DownloadAsync(OnlineRelease release, IProgress<string> progress)
    {
        using var json = JsonDocument.Parse(await Http.GetStringAsync("https://archive.org/metadata/" + Uri.EscapeDataString(release.Id)));
        var names = json.RootElement.GetProperty("files").EnumerateArray()
            .Select(f => Text(f, "name"))
            .Where(n => n.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase))
            .Take(MaxFiles)
            .ToList();

        var folder = Path.Combine(MusicFolder, Safe(release.Id));
        Directory.CreateDirectory(folder);
        var result = new List<TrackData>();
        for (int i = 0; i < names.Count; i++)
        {
            progress.Report($"Скачиваю {i + 1} из {names.Count}…");
            var target = Path.Combine(folder, Safe(Path.GetFileName(names[i])));
            if (!File.Exists(target))
            {
                var path = string.Join("/", names[i].Split('/').Select(Uri.EscapeDataString));
                await SaveFileAsync($"https://archive.org/download/{Uri.EscapeDataString(release.Id)}/{path}", target);
            }
            var data = TagReader.Read(target);
            if (data.Artist == LyricsService.Unknown && release.Creator.Length > 0) data.Artist = release.Creator;
            result.Add(data);
        }
        if (result.Count > 0)
            await File.WriteAllTextAsync(Path.Combine(folder, "LICENSE.txt"),
                $"{release.Title}\n{release.Creator}\n{release.License}\nhttps://archive.org/details/{release.Id}\n");
        return result;
    }

    internal static async Task SaveFileAsync(string url, string target)
    {
        var part = target + ".part";
        try
        {
            using var cancel = new CancellationTokenSource(TimeSpan.FromMinutes(5));
            using var response = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancel.Token);
            response.EnsureSuccessStatusCode();
            await using (var file = File.Create(part))
            await using (var stream = await response.Content.ReadAsStreamAsync(cancel.Token))
                await stream.CopyToAsync(file, cancel.Token);
            File.Move(part, target, true);
        }
        finally
        {
            if (File.Exists(part)) File.Delete(part);
        }
    }

    private static string Safe(string name)
    {
        foreach (var c in Path.GetInvalidFileNameChars().Concat(new[] { ':', '?', '*', '"', '<', '>', '|' }))
            name = name.Replace(c, '_');
        return name.Trim('.', ' ') is { Length: > 0 } clean ? clean : "file";
    }

    // Поля archive.org бывают строкой или массивом строк.
    private static string Text(JsonElement e, string name)
    {
        if (!e.TryGetProperty(name, out var v)) return "";
        if (v.ValueKind == JsonValueKind.String) return v.GetString() ?? "";
        if (v.ValueKind == JsonValueKind.Array) return string.Join(", ", v.EnumerateArray().Select(x => x.ToString()));
        return "";
    }
}
