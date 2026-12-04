using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows.Input;
using NRMusic.Services;

namespace NRMusic.ViewModels;

public sealed class OnlineItemViewModel
{
    public OnlineItemViewModel(OnlineRelease release, Action<OnlineRelease> download)
    {
        Title = release.Title.Length > 0 ? release.Title : release.Id;
        Details = $"{release.Creator}  •  {release.License}";
        DownloadCommand = new RelayCommand(() => download(release));
    }
    public OnlineItemViewModel(string title, string details, Action download)
    {
        Title = title;
        Details = details;
        DownloadCommand = new RelayCommand(download);
    }
    public string Title { get; }
    public string Details { get; }
    public ICommand DownloadCommand { get; }
}

/// <summary>Lyrics and permitted downloads.</summary>
public sealed partial class MainViewModel
{
    private bool _showLyrics, _isOffline;
    public bool ShowLyrics
    {
        get => _showLyrics;
        private set { if (Set(ref _showLyrics, value) && value) ShowDownloads = false; }
    }
    public bool IsOffline { get => _isOffline; private set => Set(ref _isOffline, value); }

    private string _lyrics = "", _lyricsMessage = "", _lyricsArtist = "", _lyricsTitle = "";
    public string Lyrics { get => _lyrics; set => Set(ref _lyrics, value ?? ""); }
    public string LyricsMessage { get => _lyricsMessage; private set => Set(ref _lyricsMessage, value); }
    public string LyricsArtist { get => _lyricsArtist; set => Set(ref _lyricsArtist, value ?? ""); }
    public string LyricsTitle { get => _lyricsTitle; set => Set(ref _lyricsTitle, value ?? ""); }

    private TrackViewModel? _lyricsTrack;
    private int _lyricsRequest;
    private ICommand? _searchLyrics, _saveLyrics;
    public ICommand SearchLyricsCommand => _searchLyrics ??= new RelayCommand(() => FetchLyrics(ignoreCache: true));
    public ICommand SaveLyricsCommand => _saveLyrics ??= new RelayCommand(async () =>
    {
        if (_lyricsTrack is null || string.IsNullOrWhiteSpace(Lyrics)) return;
        LyricsMessage = await LyricsService.SaveAsync(_lyricsTrack.FilePath, Lyrics)
            ? "Текст сохранён и доступен без интернета." : "Не удалось сохранить текст.";
    });

    private void LoadLyrics()
    {
        _lyricsTrack = CurrentTrack;
        Lyrics = "";
        if (_lyricsTrack is null) { _lyricsRequest++; LyricsMessage = "Включите трек, чтобы увидеть текст."; return; }
        (LyricsArtist, LyricsTitle) = LyricsService.Guess(_lyricsTrack.Artist, _lyricsTrack.Title);
        FetchLyrics(ignoreCache: false);
    }

    private async void FetchLyrics(bool ignoreCache)
    {
        var track = _lyricsTrack;
        if (track is null) return;
        int request = ++_lyricsRequest;
        IsOffline = false;
        LyricsMessage = "Ищу текст…";
        var result = await LyricsService.GetAsync(track.FilePath, LyricsArtist.Trim(), LyricsTitle.Trim(),
                                                  track.Duration.TotalSeconds, ignoreCache);
        if (request != _lyricsRequest) return;
        IsOffline = result.Status == LyricsStatus.Offline;
        if (result.Status == LyricsStatus.Found) Lyrics = result.Text;
        LyricsMessage = result.Status switch
        {
            LyricsStatus.Found => result.Source,
            LyricsStatus.NotFound => "Не найдено. Исправьте исполнителя и название или вставьте свой текст и нажмите «Сохранить». ",
            LyricsStatus.Offline => "Подключитесь к интернету, чтобы загрузить текст песни.",
            _ => "Сервис текстов сейчас недоступен. Попробуйте позже."
        };
    }

    public ObservableCollection<OnlineItemViewModel> OnlineResults { get; } = new();
    private bool _showDownloads, _busy;
    public bool ShowDownloads
    {
        get => _showDownloads;
        private set { if (Set(ref _showDownloads, value) && value) ShowLyrics = false; }
    }
    public bool IsBusy { get => _busy; private set => Set(ref _busy, value); }

    private string _onlineQuery = "", _onlineMessage = "Ищите музыку Creative Commons в Internet Archive или вставьте прямую HTTPS-ссылку на аудиофайл, который вам разрешено скачивать. Страницы сайтов и защищённые потоки не извлекаются.";
    public string OnlineQuery { get => _onlineQuery; set => Set(ref _onlineQuery, value ?? ""); }
    public string OnlineMessage { get => _onlineMessage; private set => Set(ref _onlineMessage, value); }

    private ICommand? _toggleDownloads, _searchOnline;
    public ICommand DownloadsCommand => _toggleDownloads ??= new RelayCommand(() => ShowDownloads = !ShowDownloads);
    public ICommand SearchOnlineCommand => _searchOnline ??= new RelayCommand(async () =>
    {
        if (IsBusy || string.IsNullOrWhiteSpace(OnlineQuery)) return;
        IsBusy = true;
        OnlineResults.Clear();
        try
        {
            if (Uri.TryCreate(OnlineQuery.Trim(), UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp))
            {
                if (uri.Scheme != Uri.UriSchemeHttps)
                {
                    OnlineMessage = "Для прямых загрузок поддерживаются только HTTPS-ссылки.";
                    return;
                }
                OnlineMessage = "Загружаю прямой аудиофайл. Скачивайте только то, на что у вас есть разрешение.";
                var data = await DirectAudioDownloadService.DownloadAsync(uri.ToString(),
                    new Progress<string>(message => { if (IsBusy) OnlineMessage = message; }));
                if (_library.All(t => !string.Equals(t.FilePath, data.Path, StringComparison.OrdinalIgnoreCase)))
                    _library.Add(Create(data));
                Refresh();
                Save();
                OnlineMessage = $"Скачано: {Path.GetFileName(data.Path)}. Файл сохранён в Music\\NRMusic\\Direct.";
                return;
            }

            OnlineMessage = "Ищу треки Creative Commons…";
            var found = await DownloadService.SearchAsync(OnlineQuery);
            foreach (var release in found) OnlineResults.Add(new OnlineItemViewModel(release, Download));

            var jamendo = new List<JamendoTrack>();
            bool jamendoFailed = false;
            if (!string.IsNullOrWhiteSpace(JamendoClientId))
            {
                try { jamendo = await JamendoService.SearchAsync(OnlineQuery, JamendoClientId); }
                catch (Exception) { jamendoFailed = true; }
            }
            foreach (var track in jamendo)
                OnlineResults.Add(new OnlineItemViewModel(track.Title, $"{track.Artist}  •  Jamendo  •  {track.License}", () => DownloadJamendo(track)));

            var total = found.Count + jamendo.Count;
            OnlineMessage = total == 0
                ? "Ничего не найдено." + (string.IsNullOrWhiteSpace(JamendoClientId) ? " Чтобы искать на Jamendo, укажите client_id в настройках." : "")
                : $"Найдено: {total} (Internet Archive: {found.Count}, Jamendo: {jamendo.Count})"
                  + (jamendoFailed ? ". Jamendo не ответил: проверьте client_id в настройках." : "");
        }
        catch (InvalidOperationException e) { OnlineMessage = e.Message; }
        catch (Exception) { OnlineMessage = "Не удалось скачать/найти. Проверьте ссылку, подключение и доступное место."; }
        finally { IsBusy = false; }
    });

    /// client_id для Jamendo (из настроек).
    public string JamendoClientId { get; set; } = "";

    private async void DownloadJamendo(JamendoTrack track)
    {
        if (IsBusy) { OnlineMessage = "Дождитесь окончания текущей загрузки."; return; }
        IsBusy = true;
        try
        {
            var data = await JamendoService.DownloadAsync(track, new Progress<string>(m => { if (IsBusy) OnlineMessage = m; }));
            if (_library.All(t => t.FilePath != data.Path)) _library.Add(Create(data));
            Refresh();
            Save();
            OnlineMessage = $"Скачано: {track.Title}. Файл в Music\\NRMusic\\Jamendo.";
        }
        catch (Exception) { OnlineMessage = "Не удалось скачать трек с Jamendo. Проверьте подключение и место на диске."; }
        finally { IsBusy = false; }
    }

    private async void Download(OnlineRelease release)
    {
        if (IsBusy) { OnlineMessage = "Дождитесь окончания текущей загрузки."; return; }
        IsBusy = true;
        try
        {
            var tracks = await DownloadService.DownloadAsync(release, new Progress<string>(m => { if (IsBusy) OnlineMessage = m; }));
            foreach (var d in tracks.Where(d => _library.All(t => t.FilePath != d.Path))) _library.Add(Create(d));
            Refresh();
            Save();
            OnlineMessage = tracks.Count == 0 ? "В этом релизе нет MP3." : $"Готово: {tracks.Count}. Треки в разделе «Все треки».";
        }
        catch (Exception) { OnlineMessage = "Загрузка не удалась. Проверьте интернет и свободное место."; }
        finally { IsBusy = false; }
    }
}
