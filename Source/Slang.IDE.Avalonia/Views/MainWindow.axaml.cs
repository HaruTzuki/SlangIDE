using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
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

        // The system draws its window buttons over the title bar: on the right on Windows and Linux, on the left on macOS.
        if (OperatingSystem.IsMacOS())
        {
            LeftSystemButtons.Width = 78;
            RightSystemButtons.Width = 0;
        }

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
                BindShortcuts(vm);
            }
        };
    }

    private bool _closeConfirmed;

    // A maximised window reaches over the screen edge by a few pixels: keep the content inside.
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == OffScreenMarginProperty)
        {
            Padding = OffScreenMargin;
        }
    }

    // Empty space in the title bar: drag moves the window, double click maximises or restores it.
    private void OnTitleBarPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        if (e.ClickCount == 2)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }
        else
        {
            BeginMoveDrag(e);
        }
    }

    /// <summary>
    /// Window level shortcuts. A MenuItem hot key does not work while its sub menu was never opened, so the keys
    /// are bound here once and shown in the menu from the same table. Ctrl on Windows and Linux, Cmd on macOS.
    /// The editor handles the edit keys itself (Undo, Cut, ...): those are only shown in the menu.
    /// </summary>
    internal static IReadOnlyList<(ICommand Command, Key Key, KeyModifiers Modifiers, bool Bind)> ShortcutTable(MainWindowViewModel vm, KeyModifiers cmd)
    {
        const KeyModifiers none = KeyModifiers.None;
        const KeyModifiers shift = KeyModifiers.Shift;
        return new (ICommand, Key, KeyModifiers, bool)[]
        {
            (vm.NewProjectCommand, Key.N, cmd | shift, true),
            (vm.OpenProjectCommand, Key.O, cmd | shift, true),
            (vm.SaveCommand, Key.S, cmd, true),
            (vm.SaveAllCommand, Key.S, cmd | shift, true),
            (vm.QuickFindCommand, Key.F, cmd, true),
            (vm.AdvancedFindCommand, Key.F, cmd | shift, true),
            (vm.GoToLineCommand, Key.G, cmd, true),
            (vm.ToggleBookmarkCommand, Key.K, cmd, true),
            (vm.NextBookmarkCommand, Key.F2, none, true),
            (vm.PreviousBookmarkCommand, Key.F2, shift, true),
            (vm.RemoveAllBookmarksCommand, Key.D, cmd, true),
            (vm.ToggleBreakpointCommand, Key.F9, none, true),
            (vm.RunCommand, Key.F5, none, true),
            (vm.StopCommand, Key.F5, shift, true),
            (vm.UndoCommand, Key.Z, cmd, false),
            (vm.RedoCommand, Key.Y, cmd, false),
            (vm.CutCommand, Key.X, cmd, false),
            (vm.CopyCommand, Key.C, cmd, false),
            (vm.PasteCommand, Key.V, cmd, false),
            (vm.SelectAllCommand, Key.A, cmd, false),
        };
    }

    private void BindShortcuts(MainWindowViewModel vm)
    {
        var cmd = Application.Current?.PlatformSettings?.HotkeyConfiguration.CommandModifiers ?? KeyModifiers.Control;
        var table = ShortcutTable(vm, cmd);

        KeyBindings.Clear();
        foreach (var (command, key, modifiers, bind) in table.Where(t => t.Bind))
        {
            KeyBindings.Add(new KeyBinding { Command = command, Gesture = new KeyGesture(key, modifiers) });
        }

        // The menu items get their command from a binding that is set after this event: show the keys once it is.
        Dispatcher.UIThread.Post(() =>
        {
            foreach (var item in AllMenuItems(MainMenu))
            {
                var entry = table.FirstOrDefault(t => ReferenceEquals(t.Command, item.Command));
                if (entry.Command is not null)
                {
                    item.InputGesture = new KeyGesture(entry.Key, entry.Modifiers);
                }
            }
        }, DispatcherPriority.Loaded);
    }

    private static IEnumerable<MenuItem> AllMenuItems(ItemsControl parent)
    {
        foreach (var item in parent.Items.OfType<MenuItem>())
        {
            yield return item;
            foreach (var child in AllMenuItems(item))
            {
                yield return child;
            }
        }
    }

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
