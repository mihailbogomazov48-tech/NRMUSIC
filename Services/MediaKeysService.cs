using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace NRMusic.Views;

/// <summary>Keyboard media shortcuts while the NRMusic window is focused.</summary>
public sealed class MediaKeysService : IDisposable
{
    private readonly Window _window;
    private readonly Action _toggle, _next, _previous;
    private readonly EventHandler<KeyEventArgs> _handler;

    public MediaKeysService(Window window, Action toggle, Action next, Action previous)
    {
        _window = window;
        _toggle = toggle;
        _next = next;
        _previous = previous;
        _handler = OnKeyDown;
        _window.AddHandler(InputElement.KeyDownEvent, _handler, Avalonia.Interactivity.RoutingStrategies.Bubble, true);
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.MediaPlayPause: _toggle(); e.Handled = true; break;
            case Key.MediaNextTrack: _next(); e.Handled = true; break;
            case Key.MediaPreviousTrack: _previous(); e.Handled = true; break;
        }
    }

    public void Dispose() => _window.RemoveHandler(InputElement.KeyDownEvent, _handler);
}
