using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Slang.IDE.Avalonia.Services;
using Slang.IDE.Core;

namespace Slang.IDE.Avalonia.ViewModels;

public partial class StartupViewModel : ViewModelBase
{
    private readonly List<RecentProjectItemViewModel> _all = new();

    public StartupViewModel()
    {
        Reload();
    }

    /// <summary>Set by the window: shows the platform file picker and returns the chosen path.</summary>
    public Func<Task<string?>>? PickProjectFile { get; set; }

    /// <summary>Set by the window: shows the New project dialog and returns the created .slangproject path.</summary>
    public Func<Task<string?>>? ShowNewProjectDialog { get; set; }

    public ObservableCollection<RecentProjectItemViewModel> Items { get; } = new();

    public string Version => AppInfo.Version;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty), nameof(EmptyMessage))]
    private string _search = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? _errorMessage;

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    public bool IsEmpty => Items.Count == 0;

    public string EmptyMessage => string.IsNullOrWhiteSpace(Search)
        ? "No recent projects yet. Open an existing project to get started."
        : $"No project matches \"{Search}\".";

    partial void OnSearchChanged(string value) => ApplyFilter();

    [RelayCommand]
    private async Task OpenProject()
    {
        if (PickProjectFile is null)
        {
            return;
        }

        var path = await PickProjectFile();
        if (!string.IsNullOrEmpty(path))
        {
            Open(path);
        }
    }

    [RelayCommand]
    private async Task NewProject()
    {
        if (ShowNewProjectDialog is null)
        {
            return;
        }

        var created = await ShowNewProjectDialog();
        if (!string.IsNullOrEmpty(created))
        {
            Open(created);
        }
    }

    [RelayCommand]
    private void DismissError() => ErrorMessage = null;

    private void Reload()
    {
        _all.Clear();

        IEnumerable<Domain.Entities.IDE.Project> recents;
        try
        {
            recents = ProjectService.LoadRecent().ToList();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not read the recent projects list: {ex.Message}";
            recents = Array.Empty<Domain.Entities.IDE.Project>();
        }

        foreach (var project in recents)
        {
            _all.Add(new RecentProjectItemViewModel(project, item => Open(item.Path), TogglePin, Remove));
        }

        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var term = Search?.Trim() ?? string.Empty;

        var filtered = _all
            .Where(x => term.Length == 0
                        || x.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                        || x.Path.Contains(term, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(x => x.IsPinned)
            .ThenByDescending(x => x.Updated);

        Items.Clear();
        foreach (var item in filtered)
        {
            Items.Add(item);
        }

        OnPropertyChanged(nameof(IsEmpty));
    }

    private void Open(string path)
    {
        if (!File.Exists(path))
        {
            ErrorMessage = $"Project file not found: {path}";
            return;
        }

        try
        {
            AppNavigator.OpenProject(path);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not open the project: {ex.Message}";
        }
    }

    private void TogglePin(RecentProjectItemViewModel item)
    {
        ProjectService.PinRecent(item.Id);
        item.IsPinned = !item.IsPinned;
        ApplyFilter();
    }

    private void Remove(RecentProjectItemViewModel item)
    {
        ProjectService.RemoveRecent(item.Id);
        _all.Remove(item);
        ApplyFilter();
    }
}
