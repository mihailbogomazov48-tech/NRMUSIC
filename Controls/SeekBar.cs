using System;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;

namespace NRMusic.Controls;

/// Полоса прогресса и громкости: клик, перетаскивание, колесо мыши.
public sealed class SeekBar : Control
{
    public static readonly StyledProperty<double> ValueProperty =
        AvaloniaProperty.Register<SeekBar, double>(nameof(Value), defaultBindingMode: BindingMode.TwoWay);
    public static readonly StyledProperty<double> MaximumProperty =
        AvaloniaProperty.Register<SeekBar, double>(nameof(Maximum), 100);
    public static readonly StyledProperty<IBrush?> FillProperty =
        AvaloniaProperty.Register<SeekBar, IBrush?>(nameof(Fill));
    public static readonly StyledProperty<IBrush?> TrackBrushProperty =
        AvaloniaProperty.Register<SeekBar, IBrush?>(nameof(TrackBrush));
    public static readonly StyledProperty<double> HoverProperty =
        AvaloniaProperty.Register<SeekBar, double>("Hover");

    static SeekBar() => AffectsRender<SeekBar>(ValueProperty, MaximumProperty, FillProperty, TrackBrushProperty, HoverProperty);

    public double Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double Maximum { get => GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    public IBrush? Fill { get => GetValue(FillProperty); set => SetValue(FillProperty, value); }
    public IBrush? TrackBrush { get => GetValue(TrackBrushProperty); set => SetValue(TrackBrushProperty, value); }

    /// true: значение применяется, когда кнопку мыши отпустили (удобно для перемотки).
    public bool CommitOnRelease { get; set; }

    private const double Pad = 9;
    private bool _dragging;
    private double _preview;

    public SeekBar()
    {
        Height = 22;
        Cursor = new Cursor(StandardCursorType.Hand);
        Transitions = new Transitions
        {
            new DoubleTransition { Property = HoverProperty, Duration = TimeSpan.FromMilliseconds(150) }
        };
    }

    public override void Render(DrawingContext context)
    {
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size)); // зона нажатия
        double hover = GetValue(HoverProperty);
        double width = Math.Max(0, Bounds.Width - Pad * 2);
        double value = _dragging ? _preview : Value;
        double part = Maximum > 0 ? Math.Clamp(value / Maximum, 0, 1) : 0;
        double h = 5 + 3 * hover, y = (Bounds.Height - h) / 2;

        context.DrawRectangle(TrackBrush, null, new Rect(Pad, y, width, h), h / 2, h / 2);
        if (part > 0)
            context.DrawRectangle(Fill, null, new Rect(Pad, y, Math.Max(h, width * part), h), h / 2, h / 2);
        double r = 6 + 2.5 * hover;
        context.DrawEllipse(Fill, null, new Point(Pad + width * part, Bounds.Height / 2), r, r);
    }

    private void MoveTo(double x)
    {
        double width = Math.Max(1, Bounds.Width - Pad * 2);
        _preview = Math.Clamp((x - Pad) / width, 0, 1) * Maximum;
        if (!CommitOnRelease) SetCurrentValue(ValueProperty, _preview);
        InvalidateVisual();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        _dragging = true;
        e.Pointer.Capture(this);
        MoveTo(e.GetPosition(this).X);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_dragging) MoveTo(e.GetPosition(this).X);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!_dragging) return;
        _dragging = false;
        SetCurrentValue(ValueProperty, _preview);
        e.Pointer.Capture(null);
        if (!IsPointerOver) SetCurrentValue(HoverProperty, 0d);
        InvalidateVisual();
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _dragging = false;
        InvalidateVisual();
    }

    protected override void OnPointerEntered(PointerEventArgs e) { base.OnPointerEntered(e); SetCurrentValue(HoverProperty, 1d); }

    protected override void OnPointerExited(PointerEventArgs e) { base.OnPointerExited(e); if (!_dragging) SetCurrentValue(HoverProperty, 0d); }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        SetCurrentValue(ValueProperty, Math.Clamp(Value + Math.Sign(e.Delta.Y) * Maximum * 0.05, 0, Maximum));
        e.Handled = true;
    }
}
