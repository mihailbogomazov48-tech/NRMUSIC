using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace NRMusic.Services;

/// <summary>
/// Downloads a user-provided direct audio-file URL. It deliberately does not extract media
/// from web pages, bypass DRM, or work around a site's download restrictions.
/// </summary>
public static class DirectAudioDownloadService
{
    private const long MaxBytes = 250L * 1024 * 1024;
    private static readonly string[] SupportedExtensions =
        { ".mp3", ".flac", ".wav", ".ogg", ".oga", ".m4a", ".aac", ".opus", ".wma" };
    private static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = true })
    {
        Timeout = TimeSpan.FromMinutes(6)
    };

    static DirectAudioDownloadService() => Http.DefaultRequestHeaders.UserAgent.ParseAdd("NRMusic/0.4");

    public static async Task<TrackData> DownloadAsync(string input, IProgress<string> progress)
    {
        if (!Uri.TryCreate(input, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps
            || !string.IsNullOrEmpty(uri.UserInfo))
            throw new InvalidOperationException("Укажите прямую HTTPS-ссылку на аудиофайл.");

        using var cancel = new CancellationTokenSource(TimeSpan.FromMinutes(6));
        using var response = await Http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancel.Token);
        response.EnsureSuccessStatusCode();

        var finalUri = response.RequestMessage?.RequestUri;
        if (finalUri is null || finalUri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("После перенаправления ссылка должна оставаться HTTPS.");

        var ext = Path.GetExtension(Uri.UnescapeDataString(finalUri.AbsolutePath));
        var mediaType = response.Content.Headers.ContentType?.MediaType ?? "";
        if (!mediaType.StartsWith("audio/", StringComparison.OrdinalIgnoreCase)
            && !SupportedExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("Ссылка ведёт не на прямой аудиофайл. Ссылки на страницы сайтов не поддерживаются.");

        if (response.Content.Headers.ContentLength is > MaxBytes)
            throw new InvalidOperationException("Файл больше допустимого лимита 250 МБ.");

        var fileName = response.Content.Headers.ContentDisposition?.FileNameStar
            ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"')
            ?? Path.GetFileName(Uri.UnescapeDataString(finalUri.AbsolutePath));
        fileName = SafeFileName(fileName);
        ext = Path.GetExtension(fileName);
        if (string.IsNullOrWhiteSpace(ext) && SupportedExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase))
            fileName += ext;
        if (string.IsNullOrWhiteSpace(Path.GetExtension(fileName))) fileName += ".mp3";

        var folder = Path.Combine(DownloadService.MusicFolder, "Direct");
        Directory.CreateDirectory(folder);
        var target = Path.Combine(folder, $"{Path.GetFileNameWithoutExtension(fileName)}-{Guid.NewGuid():N}{Path.GetExtension(fileName)}");
        var partial = target + ".part";
        try
        {
            progress.Report("Загружаю прямой аудиофайл…");
            await using var source = await response.Content.ReadAsStreamAsync(cancel.Token);
            await using var output = new FileStream(partial, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
            var buffer = new byte[81920];
            long total = 0;
            while (true)
            {
                var read = await source.ReadAsync(buffer.AsMemory(0, buffer.Length), cancel.Token);
                if (read == 0) break;
                total += read;
                if (total > MaxBytes) throw new InvalidOperationException("Файл превысил допустимый лимит 250 МБ.");
                await output.WriteAsync(buffer.AsMemory(0, read), cancel.Token);
            }
            await output.FlushAsync(cancel.Token);
            if (total == 0) throw new InvalidOperationException("Получен пустой файл.");
            File.Move(partial, target);
        }
        finally
        {
            if (File.Exists(partial)) File.Delete(partial);
        }

        progress.Report("Проверяю аудиофайл…");
        var data = TagReader.Read(target);
        if (data.Artist == LyricsService.Unknown)
            data.Artist = "Неизвестный исполнитель (прямая ссылка)";
        return data;
    }

    private static string SafeFileName(string name)
    {
        name = Path.GetFileName(name);
        foreach (var c in Path.GetInvalidFileNameChars().Concat(new[] { ':', '?', '*', '"', '<', '>', '|', '\\', '/' }))
            name = name.Replace(c, '_');
        name = name.Trim('.', ' ');
        return string.IsNullOrWhiteSpace(name) ? "audio.mp3" : name;
    }
}
