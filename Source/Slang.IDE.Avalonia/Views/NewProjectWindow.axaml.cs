using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Slang.IDE.Avalonia.ViewModels;

namespace Slang.IDE.Avalonia.Views;

public partial class NewProjectWindow : Window
{
    public NewProjectWindow()
    {
        InitializeComponent();

        var vm = new NewProjectViewModel
        {
            PickFolder = PickFolderAsync,
            CloseRequested = result => Close(result)
        };
        DataContext = vm;
    }

    private async Task<string?> PickFolderAsync()
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Choose the project location",
            AllowMultiple = false
        });

        return folders.Count == 0 ? null : folders[0].TryGetLocalPath();
    }
}
