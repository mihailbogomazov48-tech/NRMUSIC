using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace NRMusic.ViewModels;

public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void Raise(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    protected bool Set<T>(ref T field, T value, [CallerMemberName] string name = "")
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        Raise(name);
        return true;
    }
}

public sealed class RelayCommand : ICommand
{
    private readonly Action _run;
    public RelayCommand(Action run) => _run = run;
    public event EventHandler? CanExecuteChanged { add { } remove { } }
    public bool CanExecute(object? parameter) => true;
    public void Execute(object? parameter) => _run();
}

public sealed class RelayCommand<T> : ICommand
{
    private readonly Action<T?> _run;
    private readonly Func<T?, bool>? _canRun;
    public RelayCommand(Action<T?> run, Func<T?, bool>? canRun = null) { _run = run; _canRun = canRun; }
    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => _canRun?.Invoke(parameter is T t ? t : default) ?? true;
    public void Execute(object? parameter) => _run(parameter is T t ? t : default);
    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
