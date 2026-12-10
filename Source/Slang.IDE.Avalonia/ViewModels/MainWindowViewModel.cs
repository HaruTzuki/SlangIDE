using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Slang.IDE.Avalonia.Services;
using Slang.IDE.Core;

namespace Slang.IDE.Avalonia.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    public MainWindowViewModel(string projectName, string projectFile)
    {
        ProjectName = projectName;
        ProjectFile = projectFile;
        FileCount = Sessions.SlangProject?.Files.Count(f => f.FileType == Slang.IDE.Shared.Enumerations.TreeFileType.File) ?? 0;
        _statusMessage = "Ready";
    }

    /// <summary>Set by the window: New project dialog -> created .slangproject path.</summary>
    public Func<Task<string?>>? ShowNewProjectDialog { get; set; }

    /// <summary>Set by the window: file picker -> chosen .slangproject path.</summary>
    public Func<Task<string?>>? PickProjectFile { get; set; }

    /// <summary>Set by the window: opens the About dialog.</summary>
    public Action? ShowAboutDialog { get; set; }

    /// <summary>Set by the window: closes the main window (and so the application).</summary>
    public Action? CloseWindow { get; set; }

    public string ProjectName { get; }
    public string ProjectFile { get; }
    public int FileCount { get; }

    public string Title => $"{ProjectName} - {AppInfo.Title}";

    [ObservableProperty]
    private string _statusMessage;

    /// <summary>Created by the window (it needs the window for its dialogs).</summary>
    [ObservableProperty]
    private FileExplorerViewModel? _explorer;

    public void AttachExplorer(IDialogService dialogs)
    {
        var explorer = new FileExplorerViewModel(dialogs);
        explorer.StatusChanged += message => StatusMessage = message;
        Explorer = explorer;
    }

    // Filled in by the editor once it is ported
    [ObservableProperty]
    private int _line;

    [ObservableProperty]
    private int _column;

    [ObservableProperty]
    private int _position;

    public IReadOnlyList<RecentEntry> GetRecentProjects()
    {
        try
        {
            return ProjectService.LoadRecent()
                .Where(p => !string.Equals(p.Path, ProjectFile, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(p => p.Updated)
                .Take(10)
                .Select(p => new RecentEntry(p.Name, p.Path, new RelayCommand(() => OpenPath(p.Path))))
                .ToList();
        }
        catch
        {
            return Array.Empty<RecentEntry>();
        }
    }

    [RelayCommand]
    private async Task NewProject()
    {
        if (ShowNewProjectDialog is null) return;

        var created = await ShowNewProjectDialog();
        if (!string.IsNullOrEmpty(created))
        {
            OpenPath(created);
        }
    }

    [RelayCommand]
    private async Task OpenProject()
    {
        if (PickProjectFile is null) return;

        var path = await PickProjectFile();
        if (!string.IsNullOrEmpty(path))
        {
            OpenPath(path);
        }
    }

    [RelayCommand]
    private void CloseProject() => AppNavigator.CloseProject();

    [RelayCommand]
    private void Exit() => CloseWindow?.Invoke();

    [RelayCommand]
    private void About() => ShowAboutDialog?.Invoke();

    private void OpenPath(string path)
    {
        if (!File.Exists(path))
        {
            StatusMessage = $"Project file not found: {path}";
            return;
        }

        try
        {
            AppNavigator.OpenProject(path);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Could not open the project: {ex.Message}";
        }
    }
}

public sealed record RecentEntry(string Name, string Path, System.Windows.Input.ICommand OpenCommand);
