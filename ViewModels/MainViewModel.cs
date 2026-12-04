using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using NRMusic.Services;

namespace NRMusic.ViewModels;

public enum SortMode { Default, Title, Artist, Duration }

public enum CenterTabKind { Tracks, Queue, Recent, Lyrics, Stats, Settings }

public sealed partial class MainViewModel : ObservableObject
{
    private static readonly string[] AudioExtensions = { ".mp3", ".flac", ".wav", ".ogg", ".m4a" };
    private readonly List<TrackViewModel> _library = new();

    public Func<Task<string?>>? PickImage { get; set; }
    public Func<Task<string?>>? PickFolder { get; set; }
    public Func<Task<string?>>? SavePlaylistFile { get; set; }
    public Func<Task<string?>>? OpenPlaylistFile { get; set; }

    public ObservableCollection<SectionViewModel> Sections { get; }
    public ObservableCollection<PlaylistViewModel> Playlists { get; } = new();
    public ObservableCollection<TrackViewModel> VisibleTracks { get; } = new();
    public ObservableCollection<TrackViewModel> SimilarTracks { get; } = new();

    // Сортировка
    public List<string> SortOptions { get; } = new() { "По умолчанию", "По названию", "По исполнителю", "По длительности" };
    private SortMode _trackSortMode;
    public SortMode TrackSortMode
    {
        get => _trackSortMode;
        set { if (Set(ref _trackSortMode, value)) Refresh(); }
    }

    // Версия и пометка бета-сборки внизу левой панели
    public string AppVersionText
    {
        get
        {
            var version = System.Reflection.Assembly.GetExecutingAssembly()
                .GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
                .OfType<System.Reflection.AssemblyInformationalVersionAttribute>()
                .FirstOrDefault()?.InformationalVersion ?? "dev";
            return $"Версия {version} · бета-сборка для тестирования";
        }
    }

    // Вкладки центральной панели: Треки / Очередь / Недавние
    private CenterTabKind _centerTab = CenterTabKind.Tracks;
    public CenterTabKind CenterTab
    {
        get => _centerTab;
        private set
        {
            if (!Set(ref _centerTab, value)) return;
            ShowSimilar = value == CenterTabKind.Tracks && SimilarTracks.Count > 0;
            Raise(nameof(IsTracksTab)); Raise(nameof(IsQueueTab)); Raise(nameof(IsRecentTab));
            Raise(nameof(IsLyricsTab)); Raise(nameof(IsStatsTab)); Raise(nameof(IsSettingsTab));
        }
    }
    public void ShowTab(CenterTabKind tab) => CenterTab = tab;
    public bool IsTracksTab => CenterTab == CenterTabKind.Tracks;
    public bool IsQueueTab => CenterTab == CenterTabKind.Queue;
    public bool IsRecentTab => CenterTab == CenterTabKind.Recent;
    public bool IsLyricsTab => CenterTab == CenterTabKind.Lyrics;
    public bool IsStatsTab => CenterTab == CenterTabKind.Stats;
    public bool IsSettingsTab => CenterTab == CenterTabKind.Settings;
    public ICommand ShowTracksTabCommand => _showTracksTab ??= new RelayCommand(() => CenterTab = CenterTabKind.Tracks);
    public ICommand ShowQueueTabCommand => _showQueueTab ??= new RelayCommand(() => { CenterTab = CenterTabKind.Queue; });
    public ICommand ShowRecentTabCommand => _showRecentTab ??= new RelayCommand(() => { CenterTab = CenterTabKind.Recent; RefreshRecent(); });
    private ICommand? _showTracksTab, _showQueueTab, _showRecentTab;

    // Статистика профиля
    public int TotalTracksCount => _library.Count;
    public string TotalListeningText
    {
        get
        {
            var total = TimeSpan.FromSeconds(_library.Sum(t => t.Duration.TotalSeconds));
            return total.TotalHours >= 1
                ? $"{(int)total.TotalHours} ч {total.Minutes} мин"
                : $"{total.Minutes} мин";
        }
    }
    public int LikedTracksCount => _library.Count(t => t.IsLiked);

    // Похожие треки
    private bool _showSimilar;
    public bool ShowSimilar { get => _showSimilar; private set => Set(ref _showSimilar, value); }

    public ICommand ChangeAvatarCommand { get; }
    public ICommand CreatePlaylistCommand { get; }
    public ICommand AddFolderCommand { get; }
    public ICommand ChangePlaylistCoverCommand { get; }
    public ICommand ListenCommand { get; }
    public ICommand PlayPauseCommand { get; }
    public ICommand PreviousCommand { get; }
    public ICommand NextCommand { get; }
    public ICommand ToggleThemeCommand { get; }
    public ICommand RegisterCommand { get; }
    public ICommand LyricsCommand { get; }
    public ICommand RetryLyricsCommand { get; }

    // Новые команды
    public ICommand RenamePlaylistCommand { get; private set; } = null!;
    public ICommand DeletePlaylistCommand { get; private set; } = null!;
    public ICommand AddAllToQueueCommand { get; private set; } = null!;
    public ICommand SeekBackwardCommand { get; private set; } = null!;
    public ICommand SeekForwardCommand { get; private set; } = null!;
    public ICommand VolumeUpCommand { get; private set; } = null!;
    public ICommand VolumeDownCommand { get; private set; } = null!;
    public ICommand ExportPlaylistCommand { get; private set; } = null!;
    public ICommand ImportPlaylistCommand { get; private set; } = null!;

    private AudioPlayer? _player;
    private List<TrackViewModel> _queue = new();
    private bool _ended;
    public string[] Genders { get; } = { "Мужской", "Женский", "Не указывать" };

    public MainViewModel()
    {
        Sections = new()
        {
            new("Все треки", Icon("IconMusic")),
            new("Избранное", Icon("IconHeart")),
            new("Папки", Icon("IconFolder"))
        };

        ChangeAvatarCommand = new RelayCommand(async () =>
        {
            var path = await Pick(PickImage);
            if (path is null) return;
            if (LoadAvatar(path, copy: true)) Save();
        });
        CreatePlaylistCommand = new RelayCommand(() =>
        {
            var p = new PlaylistViewModel($"Новый плейлист {Playlists.Count + 1}");
            Playlists.Add(p);
            SelectedPlaylist = p;
            Save();
        });
        AddFolderCommand = new RelayCommand(async () =>
        {
            var folder = await Pick(PickFolder);
            if (folder is null) return;
            var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true };
            Status = "Добавляю треки…";
            var known = _library.Select(t => t.FilePath).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var found = await Task.Run(() => Directory.EnumerateFiles(folder, "*", options)
                .Where(f => AudioExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()) && !known.Contains(f))
                .Select(TagReader.Read)
                .ToList());
            foreach (var d in found.Where(d => _library.All(t => !string.Equals(t.FilePath, d.Path, StringComparison.OrdinalIgnoreCase))))
                _library.Add(Create(d));
            Status = $"Добавлено треков: {found.Count}";
            Refresh();
            Save();
        });
        ChangePlaylistCoverCommand = new RelayCommand(async () =>
        {
            var target = SelectedPlaylist;
            if (target is null) return;
            var path = await Pick(PickImage);
            if (path is not null && SetCopiedCover(target, path)) { Raise(nameof(AccentSource)); Save(); }
        });
        ListenCommand = new RelayCommand(() =>
        {
            if (VisibleTracks.Count == 0) return;
            SelectedTrack = VisibleTracks[0];
            Start(VisibleTracks[0]);
        });
        PlayPauseCommand = new RelayCommand(() =>
        {
            if (CurrentTrack is null) { Start(SelectedTrack ?? VisibleTracks.FirstOrDefault()); return; }
            if (_ended) { Start(CurrentTrack, keepQueue: true); return; }
            IsPlaying = !IsPlaying;
            _player?.SetPause(!IsPlaying);
        });
        PreviousCommand = new RelayCommand(() => Step(-1));
        NextCommand = new RelayCommand(() => Step(1));
        ToggleThemeCommand = new RelayCommand(() =>
        {
            var app = Application.Current!;
            app.RequestedThemeVariant = app.ActualThemeVariant == ThemeVariant.Dark ? ThemeVariant.Light : ThemeVariant.Dark;
        });

        RegisterCommand = new RelayCommand(() =>
        {
            if (!CanRegister) return;
            UserName = UserName.Trim();
            NeedsRegistration = false;
            Save();
        });
        LyricsCommand = new RelayCommand(() => { ShowLyrics = !ShowLyrics; if (ShowLyrics) LoadLyrics(); });
        RetryLyricsCommand = new RelayCommand(LoadLyrics);

        RenamePlaylistCommand = new RelayCommand<string>(name =>
        {
            if (SelectedPlaylist is null || string.IsNullOrWhiteSpace(name)) return;
            SelectedPlaylist.Name = name.Trim();
            Raise(nameof(Header));
            Save();
        });
        DeletePlaylistCommand = new RelayCommand(() =>
        {
            if (SelectedPlaylist is null) return;
            Playlists.Remove(SelectedPlaylist);
            SelectedPlaylist = Playlists.Count > 0 ? Playlists[0] : null;
            Save();
        });
        AddAllToQueueCommand = new RelayCommand(() =>
        {
            foreach (var t in VisibleTracks) AddToQueue(t);
        });
        SeekBackwardCommand = new RelayCommand(() => SeekRelative(-5));
        SeekForwardCommand = new RelayCommand(() => SeekRelative(5));
        VolumeUpCommand = new RelayCommand(() => Volume = Math.Min(100, Volume + 5));
        VolumeDownCommand = new RelayCommand(() => Volume = Math.Max(0, Volume - 5));
        ExportPlaylistCommand = new RelayCommand(async () =>
        {
            if (SelectedPlaylist is null) return;
            var path = await Pick(SavePlaylistFile);
            if (path is not null) PlaylistIoService.ExportPlaylist(SelectedPlaylist, path);
        });
        ImportPlaylistCommand = new RelayCommand(async () =>
        {
            var path = await Pick(OpenPlaylistFile);
            if (path is not null) { PlaylistIoService.ImportPlaylist(path, this); Save(); }
        });

        Restore();
        InitPlayer();
        _selectedSection = Sections[0];
        Refresh();
        PopulateSimilar();
    }

    public void SeekRelative(double seconds)
    {
        var newPos = Math.Clamp(Position + seconds, 0, Duration);
        Position = newPos;
    }

    /// Найти трек по FilePath или создать новый через TagReader.
    public TrackViewModel FindOrCreateTrack(string filePath, string title = "", string artist = "", double seconds = 0)
    {
        var existing = _library.FirstOrDefault(t => string.Equals(t.FilePath, filePath, StringComparison.OrdinalIgnoreCase));
        if (existing is not null) return existing;
        TrackData d;
        if (File.Exists(filePath) && string.IsNullOrEmpty(title))
            d = TagReader.Read(filePath);
        else
            d = new TrackData { Path = filePath, Title = string.IsNullOrEmpty(title) ? Path.GetFileNameWithoutExtension(filePath) : title, Artist = artist, Seconds = seconds };
        var t = Create(d);
        _library.Add(t);
        return t;
    }

    public void AddPlaylist(PlaylistViewModel playlist)
    {
        Playlists.Add(playlist);
        SelectedPlaylist = playlist;
    }

    private void PopulateSimilar()
    {
        SimilarTracks.Clear();
        if (CurrentTrack is null) { ShowSimilar = false; return; }
        var artist = CurrentTrack.Artist;
        var similar = _library
            .Where(t => t != CurrentTrack && string.Equals(t.Artist, artist, StringComparison.OrdinalIgnoreCase))
            .Take(6)
            .ToList();
        foreach (var t in similar) SimilarTracks.Add(t);
        ShowSimilar = SimilarTracks.Count > 0;
    }

    private void InitPlayer()
    {
        try { _player = new AudioPlayer(); }
        catch (Exception e) { Status = "Не удалось запустить LibVLC: " + e.Message; return; }

        _player.TimeChanged += seconds =>
        {
            _position = seconds;
            Raise(nameof(Position));
            Raise(nameof(PositionText));
        };
        _player.LengthChanged += seconds =>
        {
            if (CurrentTrack is null || seconds <= 0) return;
            CurrentTrack.Duration = TimeSpan.FromSeconds(seconds);
            Raise(nameof(Duration));
            Raise(nameof(DurationText));
        };
        _player.Ended += () =>
        {
            if (IsRepeat) Start(CurrentTrack, keepQueue: true);
            else if (!IsShuffle && _queue.IndexOf(CurrentTrack!) == _queue.Count - 1) { _ended = true; IsPlaying = false; }
            else Step(1);
        };
        _player.Failed += () => { _ended = true; IsPlaying = false; Status = "Не удалось воспроизвести файл"; };
    }

    private void Restore()
    {
        var data = Storage.Load();
        _volume = data.Volume;
        if (data.Profile is { } profile)
        {
            _userName = profile.Nick;
            _gender = profile.Gender;
            if (profile.AvatarPath is not null) LoadAvatar(profile.AvatarPath, copy: false);
        }
        _needsRegistration = data.Profile is null;

        foreach (var d in data.Tracks) _library.Add(Create(d));
        foreach (var p in data.Playlists)
        {
            var playlist = new PlaylistViewModel(p.Name);
            if (p.CoverPath is not null) playlist.SetCover(p.CoverPath);
            playlist.Tracks.AddRange(p.Tracks.Select(path => _library.FirstOrDefault(t => t.FilePath == path)).OfType<TrackViewModel>());
            Playlists.Add(playlist);
        }
        if (Playlists.Count == 0) Playlists.Add(new PlaylistViewModel("Мой плейлист"));
        _lastPlaylist = Playlists[0];
    }

    private void Save()
    {
        var data = new AppData
        {
            Volume = Volume,
            Profile = NeedsRegistration ? null : new ProfileData { Nick = UserName, Gender = Gender ?? "", AvatarPath = _avatarPath },
            Tracks = _library.Select(t => new TrackData
            {
                Path = t.FilePath, Title = t.Title, Artist = t.Artist, Album = t.Album,
                Seconds = t.Duration.TotalSeconds, Liked = t.IsLiked, CoverPath = t.CoverPath
            }).ToList(),
            Playlists = Playlists.Select(p => new PlaylistData
            {
                Name = p.Name, CoverPath = p.CoverPath, Tracks = p.Tracks.Select(t => t.FilePath).ToList()
            }).ToList()
        };
        if (!Storage.Save(data)) Status = "Не удалось сохранить данные";
    }

    public void Shutdown()
    {
        Save();
        _player?.Dispose();
        _player = null;
    }

    public void SetExternalStatus(string message) => Status = message;

    private string? _avatarPath;
    private bool LoadAvatar(string path, bool copy)
    {
        try
        {
            Bitmap bitmap;
            using (var s = File.OpenRead(path)) bitmap = Bitmap.DecodeToWidth(s, 192);
            _avatarPath = copy ? Storage.CopyImage(path) : path;
            Avatar = bitmap;
            return true;
        }
        catch (Exception) { Status = "Не удалось открыть изображение"; return false; }
    }

    private bool SetCopiedCover(CoverItem item, string path)
    {
        try { return item.SetCover(Storage.CopyImage(path)); }
        catch (Exception) { Status = "Не удалось открыть изображение"; return false; }
    }

    private bool _needsRegistration;
    public bool NeedsRegistration { get => _needsRegistration; private set => Set(ref _needsRegistration, value); }
    private string? _gender;
    public string? Gender { get => _gender; set { if (Set(ref _gender, value)) Raise(nameof(CanRegister)); } }
    public bool CanRegister => !string.IsNullOrWhiteSpace(UserName) && !string.IsNullOrEmpty(Gender);
    private string _status = "";
    public string Status { get => _status; private set => Set(ref _status, value); }

    private static Geometry Icon(string key)
    {
        var app = Application.Current!;
        if (app.TryGetResource(key, app.ActualThemeVariant, out var resource) && resource is Geometry geometry)
            return geometry;
        return new StreamGeometry();
    }

    private static Task<string?> Pick(Func<Task<string?>>? picker) => picker?.Invoke() ?? Task.FromResult<string?>(null);

    private TrackViewModel Create(TrackData d)
    {
        var t = new TrackViewModel(d.Title, d.Artist, TimeSpan.FromSeconds(d.Seconds), d.Path) { Album = d.Album, IsLiked = d.Liked };
        if (d.CoverPath is not null) t.SetCover(d.CoverPath);
        t.ChangeCoverCommand = new RelayCommand(async () =>
        {
            var image = await Pick(PickImage);
            if (image is not null && SetCopiedCover(t, image)) { Raise(nameof(AccentSource)); Save(); }
        });
        t.AddToPlaylistCommand = new RelayCommand(() =>
        {
            var p = SelectedPlaylist ?? _lastPlaylist;
            if (p is not null && !p.Tracks.Contains(t)) { p.Tracks.Add(t); Refresh(); Save(); }
        });
        t.AddToQueueCommand = new RelayCommand(() => AddToQueue(t));
        t.PlayCommand = new RelayCommand(() => PlayTrack(t));
        t.RemoveFromPlaylistCommand = new RelayCommand(() =>
        {
            var p = SelectedPlaylist;
            if (p is not null && p.Tracks.Remove(t)) { Refresh(); Save(); }
        });
        return t;
    }

    private Bitmap? _avatar;
    public Bitmap? Avatar { get => _avatar; set => Set(ref _avatar, value); }
    private string _userName = "";
    public string UserName { get => _userName; set { if (Set(ref _userName, value ?? "")) Raise(nameof(CanRegister)); } }
    private string _search = "";
    public string SearchText { get => _search; set { if (Set(ref _search, value ?? "")) Refresh(); } }
    private SectionViewModel? _selectedSection;
    public SectionViewModel? SelectedSection
    {
        get => _selectedSection;
        set { if (!Set(ref _selectedSection, value) || value is null) return; SelectedPlaylist = null; Refresh(); }
    }
    private PlaylistViewModel? _selectedPlaylist, _lastPlaylist;
    public PlaylistViewModel? SelectedPlaylist
    {
        get => _selectedPlaylist;
        set
        {
            if (!Set(ref _selectedPlaylist, value)) return;
            if (value is not null) { _lastPlaylist = value; SelectedSection = null; }
            Refresh();
            Raise(nameof(AccentSource));
        }
    }
    public string Header => SelectedPlaylist?.Name ?? SelectedSection?.Name ?? "Все треки";
    public string TrackCountText
    {
        get
        {
            var total = TimeSpan.FromSeconds(VisibleTracks.Sum(t => t.Duration.TotalSeconds));
            var dur = total.TotalHours >= 1
                ? $"{(int)total.TotalHours} ч {total.Minutes} мин"
                : $"{total.Minutes} мин {total.Seconds} с";
            return $"Треков: {VisibleTracks.Count} · {dur}";
        }
    }
    public string? AccentSource => SelectedPlaylist?.CoverPath ?? CurrentTrack?.CoverPath;
    private TrackViewModel? _selectedTrack;
    public TrackViewModel? SelectedTrack { get => _selectedTrack; set => Set(ref _selectedTrack, value); }
    private TrackViewModel? _current;
    public TrackViewModel? CurrentTrack { get => _current; private set => Set(ref _current, value); }
    public bool HasTrack => CurrentTrack is not null;
    public bool IsCurrentLiked
    {
        get => CurrentTrack?.IsLiked ?? false;
        set { if (CurrentTrack is null) return; CurrentTrack.IsLiked = value; Raise(nameof(IsCurrentLiked)); Refresh(); Save(); }
    }
    private bool _playing;
    public bool IsPlaying { get => _playing; set { if (Set(ref _playing, value)) Raise(nameof(PlayIcon)); } }
    public Geometry PlayIcon => Icon(IsPlaying ? "IconPause" : "IconPlay");
    private bool _shuffle, _repeat;
    public bool IsShuffle { get => _shuffle; set => Set(ref _shuffle, value); }
    public bool IsRepeat { get => _repeat; set => Set(ref _repeat, value); }
    private double _position, _volume = 70;
    public double Position
    {
        get => _position;
        set { if (Math.Abs(value - _position) < 0.5 || !Set(ref _position, value)) return; Raise(nameof(PositionText)); _player?.Seek(value); }
    }
    public double Duration => Math.Max(1, CurrentTrack?.Duration.TotalSeconds ?? 1);
    public string PositionText => TimeSpan.FromSeconds(Position).ToString(@"m\:ss");
    public string DurationText => CurrentTrack?.DurationText ?? "0:00";
    public double Volume { get => _volume; set { if (Set(ref _volume, value) && _player is not null) _player.Volume = (int)value; } }

    private void Start(TrackViewModel? track, bool keepQueue = false)
    {
        if (track is null) return;
        if (!keepQueue) _queue = VisibleTracks.ToList();
        if (!_queue.Contains(track)) _queue.Add(track);
        CurrentTrack = track;
        _position = 0;
        _ended = false;
        bool ok = File.Exists(track.FilePath) && _player is not null && _player.Play(track.FilePath, (int)Volume);
        IsPlaying = ok;
        _ended = !ok;
        Status = ok ? "" : _player is null ? "Плеер LibVLC не запущен" : "Файл не найден или не открывается";
        foreach (var n in new[] { nameof(Position), nameof(PositionText), nameof(HasTrack), nameof(IsCurrentLiked), nameof(Duration), nameof(DurationText), nameof(AccentSource) }) Raise(n);
        if (ShowLyrics) LoadLyrics();
        PopulateSimilar();
    }

    private void Step(int direction)
    {
        if (_queue.Count == 0) _queue = VisibleTracks.ToList();
        if (_queue.Count == 0) return;
        int i = CurrentTrack is null ? -1 : _queue.IndexOf(CurrentTrack);
        int next = IsShuffle ? Random.Shared.Next(_queue.Count) : i < 0 ? 0 : (i + direction + _queue.Count) % _queue.Count;
        SelectedTrack = _queue[next];
        Start(_queue[next], keepQueue: true);
    }

    private void Refresh()
    {
        IEnumerable<TrackViewModel> source =
            SelectedPlaylist is not null ? SelectedPlaylist.Tracks
            : SelectedSection?.Name == "Избранное" ? _library.Where(t => t.IsLiked)
            : SelectedSection?.Name == "Папки" ? _library.OrderBy(t => t.FilePath)
            : _library;
        var filtered = source.Where(t => SearchText.Length == 0
            || t.Title.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
            || t.Artist.Contains(SearchText, StringComparison.OrdinalIgnoreCase));
        var list = TrackSortMode switch
        {
            SortMode.Title    => filtered.OrderBy(t => t.Title, StringComparer.OrdinalIgnoreCase).ToList(),
            SortMode.Artist   => filtered.OrderBy(t => t.Artist, StringComparer.OrdinalIgnoreCase).ToList(),
            SortMode.Duration => filtered.OrderBy(t => t.Duration).ToList(),
            _                 => filtered.ToList()
        };
        if (!list.SequenceEqual(VisibleTracks))
        {
            VisibleTracks.Clear();
            foreach (var t in list) VisibleTracks.Add(t);
        }
        Raise(nameof(Header));
        Raise(nameof(TrackCountText));
        Raise(nameof(TotalTracksCount));
        Raise(nameof(LikedTracksCount));
        Raise(nameof(TotalListeningText));
    }
}
