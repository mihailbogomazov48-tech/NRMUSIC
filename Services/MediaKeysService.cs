using System;
using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Threading;

namespace NRMusic.Views;

/// <summary>
/// Windows multimedia-key hook using the global hotkey API.
/// It is optional and does not replace the application's own controls.
/// </summary>
public sealed class MediaKeysService : IDisposable
{
    [DllImport("user32.dll", SetLastAction = false)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll", SetLastAction = false)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll", SetLastAction = false)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);

    private const int MediaPlayPause = 0xB3;
    private const int MediaNext = 0xB0;
    private const int MediaPrevious = 0xB1;

    private readonly Window _window;
    private readonly Action<int> _onMediaKey;

    public MediaKeysService(Window window, Action<int> onMediaKey)
    {
        _window = window;
        _onMediaKey = onMediaKey;
        TryRegister();
    }

    private void TryRegister()
    {
        if (!OperatingSystem.IsWindows()) return;
        var handle = _window.TryGetPlatformHandle()?.Handle;
        if (handle is null or 0) { Dispatcher.UIThread.Post(TryRegister, DispatcherPriority.Loaded); return; }
        RegisterHotKey(handle.Value, 8401, 0, MediaPlayPause);
        RegisterHotKey(handle.Value, 8402, 0, MediaNext);
        RegisterHotKey(handle.Value, 8403, 0, MediaPrevious);
        _window.AddHandler(Window.KeyDownEvent, (_, _) => { });
    }

    public void Dispose()
    {
        if (!OperatingSystem.IsWindows()) return;
        var handle = _window.TryGetPlatformHandle()?.Handle;
        if (handle is null or 0) return;
        UnregisterHotKey(handle.Value, 8401);
        UnregisterHotKey(handle.Value, 8402);
        UnregisterHotKey(handle.Value, 8403);
    }
}
