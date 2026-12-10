using Avalonia.Controls;
using Avalonia.Input;
using Slang.IDE.Avalonia.Services;
using Slang.IDE.Avalonia.ViewModels;

namespace Slang.IDE.Avalonia.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        RecentMenu.SubmenuOpened += (_, _) => FillRecentMenu();

        DataContextChanged += (_, _) =>
        {
            if (DataContext is MainWindowViewModel vm)
            {
                vm.ShowNewProjectDialog = () => ProjectDialogs.NewProjectAsync(this);
                vm.PickProjectFile = () => ProjectDialogs.PickProjectFileAsync(this);
                vm.ShowAboutDialog = () => new AboutWindow().ShowDialog(this);
                vm.CloseWindow = Close;
                vm.AttachExplorer(new WindowDialogService(this));
                FillRecentMenu();
            }
        };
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
