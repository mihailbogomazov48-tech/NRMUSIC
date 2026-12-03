using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace NRMusic.Services;

public enum LyricsStatus { Found, NotFound, Offline, ServerError }

public record LyricsResult(LyricsStatus Status, string Text = "");

/// Тексты с lrclib.net. Найденный текст кэшируется и потом доступен без интернета.
public static class LyricsService
{
    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { BaseAddress = new Uri("https://lrclib.net/"), Timeout = TimeSpan.FromSeconds(10) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("NRMusic/0.2");
        return client;
    }

    public static async Task<LyricsResult> GetAsync(string artist, string title)
    {
        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(artist + "\n" + title)));
        try
        {
            var cache = Path.Combine(Storage.Folder("lyrics"), key + ".txt");
            if (File.Exists(cache)) return new(LyricsStatus.Found, await File.ReadAllTextAsync(cache));

            // Без исполнителя точный поиск невозможен: можно получить чужой текст.
            if (artist == "Неизвестный исполнитель") return new(LyricsStatus.NotFound);

            var query = $"artist_name={Uri.EscapeDataString(artist)}&track_name={Uri.EscapeDataString(title)}";
            using var response = await Http.GetAsync("api/get?" + query);
            if (response.StatusCode == HttpStatusCode.NotFound) return new(LyricsStatus.NotFound);
            if (!response.IsSuccessStatusCode) return new(LyricsStatus.ServerError);

            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            if (!json.RootElement.TryGetProperty("plainLyrics", out var lyrics)
                || lyrics.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(lyrics.GetString()))
                return new(LyricsStatus.NotFound);

            var text = lyrics.GetString()!;
            await File.WriteAllTextAsync(cache, text);
            return new(LyricsStatus.Found, text);
        }
        catch (HttpRequestException) { return new(LyricsStatus.Offline); }
        catch (TaskCanceledException) { return new(LyricsStatus.Offline); }
        catch (Exception) { return new(LyricsStatus.ServerError); }
    }
}
