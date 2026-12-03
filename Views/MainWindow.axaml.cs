using System.ComponentModel;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using NRMusic.Services;
using NRMusic.ViewModels;

namespace NRMusic.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm = new();
    private readonly DynamicAccent _accent;

    public MainWindow()
    {
        InitializeComponent();
        _accent = new DynamicAccent(this);

        _vm.PickImage = async () =>
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Выберите изображение",
                FileTypeFilter = new[] { FilePickerFileTypes.ImageAll }
            });
            return files.FirstOrDefault()?.TryGetLocalPath();
        };
        _vm.PickFolder = async () =>
        {
            var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = "Папка с музыкой" });
            return folders.FirstOrDefault()?.TryGetLocalPath();
        };

        _vm.PropertyChanged += OnVmChanged;
        ActualThemeVariantChanged += (_, _) => UpdateAccent();
        DataContext = _vm;
        Closing += (_, _) => _vm.Shutdown();
        UpdateAccent();
    }

    private void OnVmChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.AccentSource)) UpdateAccent();
    }

    private void UpdateAccent() => _accent.Apply(_vm.AccentSource);
}
