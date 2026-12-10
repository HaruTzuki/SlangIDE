using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Slang.IDE.Avalonia.Services;
using Slang.IDE.Core;
using Slang.IDE.Core.Projects;
using Slang.IDE.Shared.Enumerations;

namespace Slang.IDE.Avalonia.ViewModels;

public partial class FileExplorerViewModel : ViewModelBase
{
    private readonly IDialogService _dialogs;

    public FileExplorerViewModel(IDialogService dialogs)
    {
        _dialogs = dialogs;
        Build();
    }

    /// <summary>Raised with the file id when a file is double clicked / Enter is pressed. The editor handles it later.</summary>
    public event Action<ExplorerNodeViewModel>? FileOpenRequested;

    /// <summary>Raised after a file or folder was deleted, with the ids of everything that went away.</summary>
    public event Action<IReadOnlyList<Guid>>? ItemsDeleted;

    /// <summary>Raised after a file or folder was renamed.</summary>
    public event Action<Guid, string>? ItemRenamed;

    /// <summary>Raised with a short text about what just happened (status bar).</summary>
    public event Action<string>? StatusChanged;

    public ObservableCollection<ExplorerNodeViewModel> Roots { get; } = new();

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RenameCommand), nameof(DeleteCommand))]
    private ExplorerNodeViewModel? _selectedNode;

    private bool CanModifySelection => SelectedNode is { IsSolution: false };

    private void Build()
    {
        Roots.Clear();
        var project = Sessions.SlangProject;
        var root = new ExplorerNodeViewModel(project.Id, project.Name, TreeFileType.Solution, null) { IsExpanded = true };
        Roots.Add(root);
        AddChildren(root);
        SelectedNode = root;
    }

    private static void AddChildren(ExplorerNodeViewModel parent)
    {
        foreach (var item in ProjectItems.Children(parent.Id))
        {
            var node = new ExplorerNodeViewModel(item.Id, item.Name, item.FileType, parent) { IsExpanded = true };
            parent.InsertSorted(node);
            AddChildren(node);
        }
    }

    /// <summary>Folder (or the project) that new items go into for the current selection.</summary>
    private ExplorerNodeViewModel TargetFolder()
    {
        var node = SelectedNode ?? Roots[0];
        return node.IsFile ? node.Parent ?? Roots[0] : node;
    }

    [RelayCommand]
    private void OpenSelected()
    {
        if (SelectedNode is { IsFile: true } file)
        {
            FileOpenRequested?.Invoke(file);
        }
    }

    [RelayCommand]
    private Task NewFile() => CreateAsync(isFolder: false);

    [RelayCommand]
    private Task NewFolder() => CreateAsync(isFolder: true);

    private async Task CreateAsync(bool isFolder)
    {
        var parent = TargetFolder();
        var what = isFolder ? "folder" : "file";

        var name = await _dialogs.PromptAsync(
            isFolder ? "New folder" : "New Slang file",
            $"Name of the new {what} in \"{parent.Name}\"",
            string.Empty,
            "Create",
            text => ProjectValidation.ValidateFileName(text.Trim(), what));

        if (name is null)
        {
            return;
        }

        try
        {
            var item = isFolder ? ProjectItems.AddFolder(parent.Id, name) : ProjectItems.AddFile(parent.Id, name);
            var node = new ExplorerNodeViewModel(item.Id, item.Name, item.FileType, parent);
            parent.InsertSorted(node);
            parent.IsExpanded = true;
            SelectedNode = node;
            StatusChanged?.Invoke($"Created {item.FilePath}");
        }
        catch (Exception ex)
        {
            StatusChanged?.Invoke(ex.Message);
            await _dialogs.ConfirmAsync("Could not create the " + what, ex.Message, "OK");
        }
    }

    [RelayCommand(CanExecute = nameof(CanModifySelection))]
    private async Task Rename()
    {
        var node = SelectedNode!;
        var what = node.IsFolder ? "folder" : "file";

        var newName = await _dialogs.PromptAsync(
            $"Rename {what}",
            $"New name for \"{node.Name}\"",
            node.Name,
            "Rename",
            text => ProjectValidation.ValidateFileName(text.Trim(), what));

        if (newName is null)
        {
            return;
        }

        try
        {
            ProjectItems.Rename(node.Id, newName);
            node.Name = ProjectItems.Find(node.Id)!.Name;
            node.Parent?.Resort();
            ItemRenamed?.Invoke(node.Id, node.Name);
            StatusChanged?.Invoke($"Renamed to {node.Name}");
        }
        catch (Exception ex)
        {
            StatusChanged?.Invoke(ex.Message);
            await _dialogs.ConfirmAsync("Could not rename the " + what, ex.Message, "OK");
        }
    }

    [RelayCommand(CanExecute = nameof(CanModifySelection))]
    private async Task Delete()
    {
        var node = SelectedNode!;
        var detail = node.IsFolder ? " and everything inside it" : string.Empty;

        var confirmed = await _dialogs.ConfirmAsync(
            node.IsFolder ? "Delete folder" : "Delete file",
            $"Delete \"{node.Name}\"{detail} from disk? This cannot be undone.",
            "Delete");

        if (!confirmed)
        {
            return;
        }

        try
        {
            var parent = node.Parent!;
            var removed = new List<Guid>();
            Collect(node, removed);
            ProjectItems.Delete(node.Id);
            ItemsDeleted?.Invoke(removed);
            parent.Children.Remove(node);
            SelectedNode = parent;
            StatusChanged?.Invoke($"Deleted {node.Name}");
        }
        catch (Exception ex)
        {
            StatusChanged?.Invoke(ex.Message);
            await _dialogs.ConfirmAsync("Could not delete", ex.Message, "OK");
        }
    }

    private static void Collect(ExplorerNodeViewModel node, List<Guid> ids)
    {
        ids.Add(node.Id);
        foreach (var child in node.Children)
        {
            Collect(child, ids);
        }
    }

    [RelayCommand]
    private void ShowInFolder()
    {
        var node = SelectedNode ?? Roots[0];
        try
        {
            ShellService.RevealInFileManager(ProjectItems.GetFullPath(node.Id));
        }
        catch (Exception ex)
        {
            StatusChanged?.Invoke($"Could not open the file manager: {ex.Message}");
        }
    }
}
