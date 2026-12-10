using Avalonia.Controls;
using Avalonia.Input;
using Slang.IDE.Core.Layout;
using Slang.IDE.Avalonia.Services;
using Slang.IDE.Avalonia.ViewModels;

namespace Slang.IDE.Avalonia.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        Closing += OnClosing;
        Closed += (_, _) => (DataContext as MainWindowViewModel)?.StopRunning();

        RecentMenu.SubmenuOpened += (_, _) => FillRecentMenu();

        DataContextChanged += (_, _) =>
        {
            if (DataContext is MainWindowViewModel vm)
            {
                vm.ShowNewProjectDialog = () => ProjectDialogs.NewProjectAsync(this);
                vm.PickProjectFile = () => ProjectDialogs.PickProjectFileAsync(this);
                vm.ShowAboutDialog = () => new AboutWindow().ShowDialog(this);
                vm.CloseWindow = Close;
                vm.ConfirmDiscard = message => new ConfirmWindow("Unsaved changes", message + " Discard them?", "Discard").ShowDialog<bool>(this);
                vm.AttachExplorer(new WindowDialogService(this));
                FillRecentMenu();
                ApplyLayout(vm);
            }
        };
    }

    private bool _closeConfirmed;

    private void ApplyLayout(MainWindowViewModel vm)
    {
        var columns = WorkspaceGrid.ColumnDefinitions;
        var rows = CenterGrid.RowDefinitions;
        columns[0].Width = new GridLength(vm.Layout.ExplorerWidth);
        rows[2].Height = new GridLength(vm.Layout.ToolsHeight);
        UpdateSizes(vm);

        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(MainWindowViewModel.ExplorerVisible) or nameof(MainWindowViewModel.ToolsVisible))
            {
                UpdateSizes(vm);
            }
        };
    }

    // Hidden panels give their space back; the last size is remembered for when they come back.
    private void UpdateSizes(MainWindowViewModel vm)
    {
        var column = WorkspaceGrid.ColumnDefinitions[0];
        var row = CenterGrid.RowDefinitions[2];

        if (!vm.ExplorerVisible)
        {
            RememberExplorerWidth();
            column.MinWidth = 0;
            column.Width = new GridLength(0);
        }
        else
        {
            column.MinWidth = WorkspaceLayout.MinSize;
            column.Width = new GridLength(vm.Layout.ExplorerWidth);
        }

        if (!vm.ToolsVisible)
        {
            RememberToolsHeight();
            row.MinHeight = 0;
            row.Height = new GridLength(0);
        }
        else
        {
            row.MinHeight = WorkspaceLayout.MinSize;
            row.Height = new GridLength(vm.Layout.ToolsHeight);
        }
    }

    private void RememberExplorerWidth()
    {
        if (DataContext is MainWindowViewModel vm && ExplorerPanel.Bounds.Width >= WorkspaceLayout.MinSize)
        {
            vm.Layout.ExplorerWidth = ExplorerPanel.Bounds.Width;
        }
    }

    private void RememberToolsHeight()
    {
        if (DataContext is MainWindowViewModel vm && ToolsPanel.Bounds.Height >= WorkspaceLayout.MinSize)
        {
            vm.Layout.ToolsHeight = ToolsPanel.Bounds.Height;
        }
    }

    private void SaveLayout()
    {
        if (DataContext is MainWindowViewModel vm)
        {
            RememberExplorerWidth();
            RememberToolsHeight();
            vm.SaveLayout(0, 0);
        }
    }

    private async void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        SaveLayout();

        if (_closeConfirmed || DataContext is not MainWindowViewModel vm || !vm.HasUnsavedChanges || vm.ChangesDiscarded)
        {
            return;
        }

        e.Cancel = true;
        if (await vm.CanCloseWindowAsync())
        {
            _closeConfirmed = true;
            Close();
        }
    }

    private void OnExplorerDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is MainWindowViewModel { Explorer: { } explorer })
        {
            explorer.OpenSelectedCommand.Execute(null);
        }
    }

    private void FillRecentMenu()
    {
        if (DataContext is not MainWindowViewModel vm)
        {
            return;
        }

        RecentMenu.Items.Clear();

        var recent = vm.GetRecentProjects();
        if (recent.Count == 0)
        {
            RecentMenu.Items.Add(new MenuItem { Header = "(no other recent projects)", IsEnabled = false });
            return;
        }

        foreach (var entry in recent)
        {
            RecentMenu.Items.Add(new MenuItem
            {
                Header = $"{entry.Name}  ({entry.Path})",
                Command = entry.OpenCommand
            });
        }
    }
}
