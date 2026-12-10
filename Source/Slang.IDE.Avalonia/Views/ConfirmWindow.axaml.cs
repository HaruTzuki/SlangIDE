using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Slang.IDE.Avalonia.Views;

public partial class ConfirmWindow : Window
{
    public ConfirmWindow()
    {
        InitializeComponent();
    }

    public ConfirmWindow(string title, string message, string confirmText) : this()
    {
        Title = title;
        MessageText.Text = message;
        OkButton.Content = confirmText;
    }

    private void OnOk(object? sender, RoutedEventArgs e) => Close(true);

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(false);
}
