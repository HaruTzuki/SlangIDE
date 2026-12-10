using Avalonia.Controls;
using Slang.IDE.Avalonia.Services;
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
                vm.PickProjectFile = () => ProjectDialogs.PickProjectFileAsync(this);
                vm.ShowNewProjectDialog = () => ProjectDialogs.NewProjectAsync(this);
            }
        };
    }
}
