using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Slang.IDE.Avalonia.ViewModels;

namespace Slang.IDE.Avalonia.Views;

public partial class StartupWindow : Window
{
    public StartupWindow()
    {
        InitializeComponent();
        DataContextChanged += (_, _) =>
        {
            if (DataContext is StartupViewModel vm)
            {
                vm.PickProjectFile = PickProjectFileAsync;
                vm.ShowNewProjectDialog = () => new NewProjectWindow().ShowDialog<string?>(this);
            }
        };
    }

    private async Task<string?> PickProjectFileAsync()
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open Slang project",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Slang project") { Patterns = new[] { "*.slangproject" } }
            }
        });

        return files.Count == 0 ? null : files[0].TryGetLocalPath();
    }
}
