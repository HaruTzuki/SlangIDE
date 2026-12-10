using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Slang.IDE.Avalonia.Services;
using Slang.IDE.Core;
using Slang.IDE.Core.Layout;
using Slang.IDE.Core.Projects;

namespace Slang.IDE.Avalonia.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    public MainWindowViewModel(string projectName, string projectFile)
    {
        ProjectName = projectName;
        ProjectFile = projectFile;
        FileCount = Sessions.SlangProject?.Files.Count(f => f.FileType == Slang.IDE.Shared.Enumerations.TreeFileType.File) ?? 0;
        _statusMessage = "Ready";

        Layout = WorkspaceLayout.Load(AppInfo.LayoutPath);
        _explorerVisible = Layout.ExplorerVisible;
        _toolsVisible = Layout.ToolsVisible;
        _selectedTool = Layout.SelectedTool;

        Output.WriteLine("=== Slang IDE Output ===", OutputViewModel.ErrorBrush);
        Bookmarks.NavigateRequested += OpenLocation;
        Breakpoints.NavigateRequested += OpenLocation;
    }

    // ---- Panels and layout -------------------------------------------------------------------

    public WorkspaceLayout Layout { get; }

    public OutputViewModel Output { get; } = new();
    public LocationListViewModel Bookmarks { get; } = new("No bookmarks yet. Toggle one in the editor with Ctrl+K.");
    public LocationListViewModel Breakpoints { get; } = new("No breakpoints.");

    [ObservableProperty]
    private bool _explorerVisible;

    [ObservableProperty]
    private bool _toolsVisible;

    /// <summary>0 output, 1 bookmarks, 2 breakpoints.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(OutputSelected), nameof(BookmarksSelected), nameof(BreakpointsSelected))]
    private int _selectedTool;

    public bool OutputSelected => ToolsVisible && SelectedTool == 0;
    public bool BookmarksSelected => ToolsVisible && SelectedTool == 1;
    public bool BreakpointsSelected => ToolsVisible && SelectedTool == 2;

    partial void OnToolsVisibleChanged(bool value)
    {
        OnPropertyChanged(nameof(OutputSelected));
        OnPropertyChanged(nameof(BookmarksSelected));
        OnPropertyChanged(nameof(BreakpointsSelected));
    }

    [RelayCommand]
    private void ToggleExplorer() => ExplorerVisible = !ExplorerVisible;

    [RelayCommand]
    private void ShowOutput() => ShowTool(0);

    [RelayCommand]
    private void ShowBookmarks() => ShowTool(1);

    [RelayCommand]
    private void ShowBreakpoints() => ShowTool(2);

    [RelayCommand]
    private void HideTools() => ToolsVisible = false;

    private void ShowTool(int index)
    {
        SelectedTool = index;
        ToolsVisible = true;
    }

    /// <summary>Stores the panel state; sizes are given by the window, which owns the splitters.</summary>
    public void SaveLayout(double explorerWidth, double toolsHeight)
    {
        Layout.ExplorerVisible = ExplorerVisible;
        Layout.ToolsVisible = ToolsVisible;
        Layout.SelectedTool = SelectedTool;
        if (explorerWidth > 0) Layout.ExplorerWidth = explorerWidth;
        if (toolsHeight > 0) Layout.ToolsHeight = toolsHeight;
        Layout.Save(AppInfo.LayoutPath);
    }

    private void OpenLocation(CodeLocation location)
    {
        var item = ProjectItems.Find(location.FileId);
        if (item is null)
        {
            StatusMessage = $"{location.File} is no longer part of the project";
            return;
        }

        var tab = OpenFileById(item.Id, item.Name);
        tab?.GoToLine(location.Line);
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
        explorer.FileOpenRequested += OpenFile;
        explorer.ItemsDeleted += CloseTabsOf;
        explorer.ItemRenamed += (id, name) =>
        {
            var tab = Tabs.FirstOrDefault(t => t.FileId == id);
            if (tab is not null)
            {
                tab.Title = name;
            }
        };
        Explorer = explorer;
    }

    public ObservableCollection<EditorTabViewModel> Tabs { get; } = new();

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand), nameof(UndoCommand), nameof(RedoCommand), nameof(CloseTabCommand))]
    private EditorTabViewModel? _selectedTab;

    public bool HasTabs => Tabs.Count > 0;
    public bool HasNoTabs => Tabs.Count == 0;

    // Caret and zoom of the selected editor, shown in the status bar
    public int Line => SelectedTab?.Line ?? 0;
    public int Column => SelectedTab?.Column ?? 0;
    public int Position => SelectedTab?.Position ?? 0;
    public string Zoom => SelectedTab is null ? string.Empty : $"Zoom: {SelectedTab.ZoomPercent}%";

    /// <summary>Set by the window: asks whether unsaved changes may be thrown away.</summary>
    public Func<string, Task<bool>>? ConfirmDiscard { get; set; }

    /// <summary>True once the user agreed to lose unsaved changes (so closing the window does not ask again).</summary>
    public bool ChangesDiscarded { get; private set; }

    public bool HasUnsavedChanges => Tabs.Any(t => t.IsDirty);

    partial void OnSelectedTabChanging(EditorTabViewModel? value)
    {
        if (SelectedTab is { } old)
        {
            old.PropertyChanged -= OnSelectedTabPropertyChanged;
            old.Document.UndoStack.PropertyChanged -= OnUndoStackChanged;
        }
    }

    partial void OnSelectedTabChanged(EditorTabViewModel? value)
    {
        if (value is not null)
        {
            value.PropertyChanged += OnSelectedTabPropertyChanged;
            value.Document.UndoStack.PropertyChanged += OnUndoStackChanged;
        }

        RaiseCaretChanged();
        SaveAllCommand.NotifyCanExecuteChanged();
    }

    private void OnSelectedTabPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        RaiseCaretChanged();
        if (e.PropertyName == nameof(EditorTabViewModel.IsDirty))
        {
            SaveCommand.NotifyCanExecuteChanged();
            SaveAllCommand.NotifyCanExecuteChanged();
        }
    }

    private void OnUndoStackChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        UndoCommand.NotifyCanExecuteChanged();
        RedoCommand.NotifyCanExecuteChanged();
    }

    private void RaiseCaretChanged()
    {
        OnPropertyChanged(nameof(Line));
        OnPropertyChanged(nameof(Column));
        OnPropertyChanged(nameof(Position));
        OnPropertyChanged(nameof(Zoom));
        UndoCommand.NotifyCanExecuteChanged();
        RedoCommand.NotifyCanExecuteChanged();
    }

    private void OnTabsChanged()
    {
        OnPropertyChanged(nameof(HasTabs));
        OnPropertyChanged(nameof(HasNoTabs));
        SaveAllCommand.NotifyCanExecuteChanged();
    }

    private void OpenFile(ExplorerNodeViewModel node) => OpenFileById(node.Id, node.Name);

    private EditorTabViewModel? OpenFileById(Guid id, string name)
    {
        var existing = Tabs.FirstOrDefault(t => t.FileId == id);
        if (existing is not null)
        {
            SelectedTab = existing;
            return existing;
        }

        try
        {
            var tab = new EditorTabViewModel(id, name);
            tab.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(EditorTabViewModel.IsDirty))
                {
                    SaveAllCommand.NotifyCanExecuteChanged();
                }
            };
            Tabs.Add(tab);
            SelectedTab = tab;
            OnTabsChanged();
            return tab;
        }
        catch (Exception ex)
        {
            StatusMessage = $"Could not open {name}: {ex.Message}";
            return null;
        }
    }

    private void CloseTabsOf(IReadOnlyList<Guid> deletedIds)
    {
        foreach (var tab in Tabs.Where(t => deletedIds.Contains(t.FileId)).ToList())
        {
            RemoveTab(tab);
        }
    }

    private void RemoveTab(EditorTabViewModel tab)
    {
        var index = Tabs.IndexOf(tab);
        Tabs.Remove(tab);
        if (SelectedTab == tab || SelectedTab is null)
        {
            SelectedTab = Tabs.Count == 0 ? null : Tabs[Math.Min(index, Tabs.Count - 1)];
        }

        OnTabsChanged();
    }

    private bool CanUseSelectedTab() => SelectedTab is not null;
    private bool CanUndo() => SelectedTab?.Document.UndoStack.CanUndo == true;
    private bool CanRedo() => SelectedTab?.Document.UndoStack.CanRedo == true;
    private bool CanSaveAll() => Tabs.Any(t => t.IsDirty);

    [RelayCommand(CanExecute = nameof(CanUseSelectedTab))]
    private void Save() => SaveTab(SelectedTab!);

    [RelayCommand(CanExecute = nameof(CanSaveAll))]
    private void SaveAll()
    {
        foreach (var tab in Tabs.Where(t => t.IsDirty).ToList())
        {
            SaveTab(tab);
        }
    }

    private void SaveTab(EditorTabViewModel tab)
    {
        try
        {
            tab.Save();
            StatusMessage = $"Saved {tab.Title}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Could not save {tab.Title}: {ex.Message}";
        }
    }

    [RelayCommand(CanExecute = nameof(CanUndo))]
    private void Undo() => SelectedTab?.Document.UndoStack.Undo();

    [RelayCommand(CanExecute = nameof(CanRedo))]
    private void Redo() => SelectedTab?.Document.UndoStack.Redo();

    [RelayCommand]
    private async Task CloseTab(EditorTabViewModel? tab)
    {
        tab ??= SelectedTab;
        if (tab is null)
        {
            return;
        }

        if (tab.IsDirty && ConfirmDiscard is not null && !await ConfirmDiscard($"\"{tab.Title}\" has unsaved changes."))
        {
            return;
        }

        RemoveTab(tab);
    }

    /// <summary>Asks before the project is left or replaced; true when it is fine to go on.</summary>
    private async Task<bool> ConfirmLeaveAsync()
    {
        if (!HasUnsavedChanges || ChangesDiscarded)
        {
            return true;
        }

        if (ConfirmDiscard is null || !await ConfirmDiscard("There are unsaved changes."))
        {
            return false;
        }

        ChangesDiscarded = true;
        return true;
    }

    /// <summary>Called by the window when it is about to close.</summary>
    public async Task<bool> CanCloseWindowAsync() => await ConfirmLeaveAsync();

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
    private async Task CloseProject()
    {
        if (await ConfirmLeaveAsync())
        {
            AppNavigator.CloseProject();
        }
    }

    [RelayCommand]
    private void Exit() => CloseWindow?.Invoke();

    [RelayCommand]
    private void About() => ShowAboutDialog?.Invoke();

    private async void OpenPath(string path)
    {
        if (!await ConfirmLeaveAsync())
        {
            return;
        }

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
