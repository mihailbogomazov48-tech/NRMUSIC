using System;
using Avalonia.Threading;
using LibVLCSharp.Shared;

namespace NRMusic.Services;

/// Обёртка над LibVLC. События приходят в UI-поток.
public sealed class AudioPlayer : IDisposable
{
    private readonly LibVLC _vlc;
    private readonly MediaPlayer _player;

    private int _volume = 70;

    public event Action<double>? TimeChanged;    // секунды
    public event Action<double>? LengthChanged;  // секунды
    public event Action? Ended;
    public event Action? Failed;

    public AudioPlayer()
    {
        Core.Initialize();
        _vlc = new LibVLC("--no-video");
        _player = new MediaPlayer(_vlc);
        // Из потока VLC нельзя напрямую управлять плеером, поэтому Post.
        _player.TimeChanged += (_, e) => Post(() => TimeChanged?.Invoke(e.Time / 1000.0));
        _player.LengthChanged += (_, e) => Post(() => LengthChanged?.Invoke(e.Length / 1000.0));
        // VLC может не принять громкость до начала звука, поэтому задаём ещё раз.
        _player.Playing += (_, _) => Post(() => { if (!_disposed) _player.Volume = _volume; });
        _player.EndReached += (_, _) => Post(() => Ended?.Invoke());
        _player.EncounteredError += (_, _) => Post(() => Failed?.Invoke());
    }

    private static void Post(Action a) => Dispatcher.UIThread.Post(a);

    public bool Play(string path, int volume)
    {
        using var media = new Media(_vlc, path, FromType.FromPath);
        _volume = volume;
        bool ok = _player.Play(media);
        _player.Volume = volume;
        return ok;
    }

    public void SetPause(bool pause) => _player.SetPause(pause);
    public void Seek(double seconds) { if (_player.IsSeekable) _player.Time = (long)(seconds * 1000); }
    public int Volume { set { _volume = value; _player.Volume = value; } }

    private bool _disposed;

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _player.Stop();
        _player.Dispose();
        _vlc.Dispose();
    }
}
