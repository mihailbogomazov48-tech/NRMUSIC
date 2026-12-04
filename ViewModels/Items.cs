using System;
using System.Windows.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace NRMusic.ViewModels;

public record SectionViewModel(string Name, Geometry Icon);

public abstract class CoverItem : ObservableObject
{
    private Bitmap? _cover;
    public Bitmap? Cover { get => _cover; private set => Set(ref _cover, value); }
    public string? CoverPath { get; private set; }

    public bool SetCover(string path)
    {
        try
        {
            using var stream = System.IO.File.OpenRead(path);
            var bitmap = Bitmap.DecodeToWidth(stream, 320);
            CoverPath = path;
            Cover = bitmap;
            return true;
        }
        catch (Exception) { return false; }
    }
}

public sealed class PlaylistViewModel : CoverItem
{
    public PlaylistViewModel(string name) => _name = name;
    private string _name;
    public string Name { get => _name; set => Set(ref _name, value); }
    public System.Collections.Generic.List<TrackViewModel> Tracks { get; } = new();
}

public sealed class TrackViewModel : CoverItem
{
    public TrackViewModel(string title, string artist, TimeSpan duration, string filePath)
    {
        Title = title; Artist = artist; Duration = duration; FilePath = filePath;
    }
    public string Title { get; }
    public string Artist { get; }
    private TimeSpan _duration;
    public TimeSpan Duration
    {
        get => _duration;
        set { if (Set(ref _duration, value)) Raise(nameof(DurationText)); }
    }
    public string Album { get; set; } = "";
    public string FilePath { get; }
    public bool IsLiked { get; set; }
    public string DurationText => Duration == TimeSpan.Zero ? "—:—" : Duration.ToString(@"m\:ss");
    public ICommand? ChangeCoverCommand { get; set; }
    public ICommand? AddToPlaylistCommand { get; set; }
    public ICommand? AddToQueueCommand { get; set; }
    public ICommand? PlayCommand { get; set; }
    public ICommand? RemoveFromPlaylistCommand { get; set; }
}
