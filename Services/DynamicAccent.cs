using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using SkiaSharp;

namespace NRMusic.Services;

/// Подстраивает акцентные кисти окна под цвет обложки (упрощённый Material You).
public sealed class DynamicAccent
{
    private static readonly string[] Keys =
    {
        "PrimaryBrush", "OnPrimaryBrush", "PrimaryContainerBrush",
        "OnPrimaryContainerBrush", "SecondaryContainerBrush", "OnSecondaryContainerBrush"
    };

    private readonly Window _window;
    private DispatcherTimer? _timer;

    public DynamicAccent(Window window) => _window = window;

    public void Apply(string? imagePath)
    {
        _timer?.Stop();
        var seed = imagePath is null ? null : Extract(imagePath);
        if (seed is null)
        {
            foreach (var key in Keys) _window.Resources.Remove(key);
            return;
        }

        var (h, s) = seed.Value;
        bool dark = _window.ActualThemeVariant == ThemeVariant.Dark;
        Color Tone(double sat, double light) => new HslColor(1, h, sat, light).ToRgb();

        Color[] target = dark
            ? new[] { Tone(s, .80), Tone(s, .20), Tone(s * .7, .35), Tone(s, .92), Tone(s * .3, .30), Tone(s, .92) }
            : new[] { Tone(s * .8, .40), Colors.White, Tone(s, .90), Tone(s, .15), Tone(s * .6, .90), Tone(s * .5, .15) };

        Color[] start = Keys.Select((k, i) =>
            _window.TryFindResource(k, _window.ActualThemeVariant, out var r) && r is ISolidColorBrush b
                ? b.Color : target[i]).ToArray();

        int step = 0;
        const int steps = 12; // ~200 мс
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _timer.Tick += (_, _) =>
        {
            double t = ++step / (double)steps;
            for (int i = 0; i < Keys.Length; i++)
                _window.Resources[Keys[i]] = new SolidColorBrush(Mix(start[i], target[i], t));
            if (step >= steps) _timer!.Stop();
        };
        _timer.Start();
    }

    private static Color Mix(Color a, Color b, double t)
    {
        byte L(byte x, byte y) => (byte)Math.Round(x + (y - x) * t);
        return Color.FromRgb(L(a.R, b.R), L(a.G, b.G), L(a.B, b.B));
    }

    /// Доминирующий тон: гистограмма по оттенку, взвешенная насыщенностью.
    private static (double Hue, double Saturation)? Extract(string path)
    {
        using var source = SKBitmap.Decode(path);
        if (source is null) return null;

        var buckets = new Dictionary<int, (double W, double H, double S)>();
        int dx = Math.Max(1, source.Width / 48), dy = Math.Max(1, source.Height / 48);
        for (int y = 0; y < source.Height; y += dy)
        for (int x = 0; x < source.Width; x += dx)
        {
            source.GetPixel(x, y).ToHsl(out var h, out var s, out var l);
            if (s < 20 || l < 12 || l > 90) continue;
            double w = s / 100.0;
            int key = (int)(h / 20);
            buckets.TryGetValue(key, out var v);
            buckets[key] = (v.W + w, v.H + h * w, v.S + s / 100.0 * w);
        }
        if (buckets.Count == 0) return null;
        var best = buckets.Values.OrderByDescending(v => v.W).First();
        return (best.H / best.W, Math.Clamp(best.S / best.W, .35, .85));
    }
}
