using Avalonia.Controls;
using Avalonia.Input;
using Slang.IDE.Avalonia.ViewModels;

namespace Slang.IDE.Avalonia.Views;

public partial class LocationListView : UserControl
{
    public LocationListView()
    {
        InitializeComponent();
    }

    private void OnDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is LocationListViewModel vm)
        {
            vm.OpenCommand.Execute(null);
        }
    }
}
