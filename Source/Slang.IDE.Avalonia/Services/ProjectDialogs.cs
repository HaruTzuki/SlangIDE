using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Slang.IDE.Avalonia.Views;

namespace Slang.IDE.Avalonia.Services;

/// <summary>Dialogs shared by the start page and the main window.</summary>
public static class ProjectDialogs
{
    /// <summary>Shows the New project dialog; returns the created .slangproject path or null.</summary>
    public static Task<string?> NewProjectAsync(Window owner) => new NewProjectWindow().ShowDialog<string?>(owner);

    /// <summary>Shows the platform file picker for a .slangproject; returns the chosen path or null.</summary>
    public static async Task<string?> PickProjectFileAsync(TopLevel owner)
    {
        var files = await owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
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
