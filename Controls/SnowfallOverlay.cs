using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;

namespace NRMusic.Controls;

/// <summary>Subtle animated snow overlay. It never intercepts input.</summary>
public sealed class SnowfallOverlay : Control
{
    private readonly DispatcherTimer _timer;
    private readonly List<Flake> _flakes = new();
    private readonly Random _random = new();
    private bool _isSnowing;

    public SnowfallOverlay()
    {
        IsHitTestVisible = false;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
        _timer.Tick += (_, _) => Animate();
    }

    public bool IsSnowing
    {
        get => _isSnowing;
        set
        {
            if (_isSnowing == value) return;
            _isSnowing = value;
            if (value) _timer.Start(); else _timer.Stop();
            InvalidateVisual();
        }
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (!IsSnowing || Bounds.Width <= 0 || Bounds.Height <= 0) return;
        var brush = new SolidColorBrush(Color.FromArgb(155, 255, 255, 255));
        foreach (var flake in _flakes)
            context.DrawEllipse(brush, null, new Point(flake.X, flake.Y), flake.Size, flake.Size);
    }

    private void Animate()
    {
        var width = Bounds.Width;
        var height = Bounds.Height;
        if (width <= 0 || height <= 0) return;

        while (_flakes.Count < Math.Clamp((int)(width * height / 14500), 28, 110))
            _flakes.Add(new Flake(_random.NextDouble() * width, _random.NextDouble() * height,
                0.7 + _random.NextDouble() * 2.2, 0.8 + _random.NextDouble() * 2.4));

        for (var i = 0; i < _flakes.Count; i++)
        {
            var f = _flakes[i];
            f.Y += f.Speed;
            f.X += Math.Sin((f.Y + i * 7) / 32) * 0.45;
            if (f.Y > height + 4) { f.Y = -4; f.X = _random.NextDouble() * width; }
            if (f.X < -4) f.X = width + 4;
            if (f.X > width + 4) f.X = -4;
            _flakes[i] = f;
        }
        InvalidateVisual();
    }

    private struct Flake
    {
        public Flake(double x, double y, double size, double speed) { X = x; Y = y; Size = size; Speed = speed; }
        public double X;
        public double Y;
        public double Size;
        public double Speed;
    }
}
