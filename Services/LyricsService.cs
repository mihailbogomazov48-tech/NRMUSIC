using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace NRMusic.Services;

public enum LyricsStatus { Found, NotFound, Offline, ServerError }

public record LyricsResult(LyricsStatus Status, string Text = "", string Source = "");

/// Тексты с lrclib.net. Найденный или введённый вручную текст хранится локально.
public static class LyricsService
{
    public const string Unknown = "Неизвестный исполнитель";
    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { BaseAddress = new Uri("https://lrclib.net/"), Timeout = TimeSpan.FromSeconds(12) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("NRMusic/0.3");
        return client;
    }

    /// Убирает из названия мусор и разбирает имя вида «Исполнитель - Название».
    public static (string Artist, string Title) Guess(string artist, string title)
    {
        string Clean(string s)
        {
            s = s.Replace('_', ' ');
            s = Regex.Replace(s, @"\([^)]*\)|\[[^\]]*\]", " ");
            s = Regex.Replace(s, @"\b\S+\.(ru|com|net|org|me)\b", " ", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"^\s*\d{1,3}\s*[.\-)]\s+", "");
            return Regex.Replace(s, @"\s+", " ").Trim(' ', '-');
        }

        var t = Clean(title);
        var a = artist == Unknown ? "" : Clean(artist);
        if (a.Length == 0)
        {
            var parts = Regex.Split(t, @"\s+[-–—]\s+");
            if (parts.Length >= 2) { a = parts[0]; t = string.Join(" - ", parts.Skip(1)); }
        }
        return (a, t);
    }

    private static string CacheFile(string trackPath) => Path.Combine(
        Storage.Folder("lyrics"), Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(trackPath))) + ".txt");

    public static async Task<bool> SaveAsync(string trackPath, string text)
    {
        try { await File.WriteAllTextAsync(CacheFile(trackPath), text); return true; }
        catch (Exception) { return false; }
    }

    public static async Task<LyricsResult> GetAsync(string trackPath, string artist, string title, double seconds, bool ignoreCache)
    {
        try
        {
            var cache = CacheFile(trackPath);
            if (!ignoreCache && File.Exists(cache))
                return new(LyricsStatus.Found, await File.ReadAllTextAsync(cache), "Сохранённый текст");
            if (string.IsNullOrWhiteSpace(title)) return new(LyricsStatus.NotFound);

            var t = Uri.EscapeDataString(title);
            var a = Uri.EscapeDataString(artist);
            var queries = artist.Length > 0
                ? new[] { $"track_name={t}&artist_name={a}", "q=" + Uri.EscapeDataString(artist + " " + title), "q=" + t }
                : new[] { "track_name=" + t, "q=" + t };

            foreach (var query in queries)
            {
                using var response = await Http.GetAsync("api/search?" + query);
                if (response.StatusCode == HttpStatusCode.NotFound) continue;
                if (!response.IsSuccessStatusCode) return new(LyricsStatus.ServerError);

                using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                var best = json.RootElement.EnumerateArray()
                    .Where(e => Str(e, "plainLyrics").Length > 0)
                    // Сначала совпадающие по длительности, внутри группы порядок сервиса.
                    .OrderBy(e => seconds > 0 && Math.Abs(Num(e, "duration") - seconds) <= 5 ? 0 : 1)
                    .Select(e => (JsonElement?)e)
                    .FirstOrDefault();
                if (best is not { } found) continue;

                var text = Str(found, "plainLyrics");
                await SaveAsync(trackPath, text);
                return new(LyricsStatus.Found, text, $"Найдено: {Str(found, "artistName")} — {Str(found, "trackName")}");
            }
            return new(LyricsStatus.NotFound);
        }
        catch (HttpRequestException) { return new(LyricsStatus.Offline); }
        catch (TaskCanceledException) { return new(LyricsStatus.Offline); }
        catch (Exception) { return new(LyricsStatus.ServerError); }
    }

    private static string Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

    private static double Num(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : 0;
}
