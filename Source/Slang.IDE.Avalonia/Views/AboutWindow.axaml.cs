using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Slang.IDE.Avalonia.Views;

public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();
        TitleText.Text = "Slang IDE";
        VersionText.Text = $"ALPHA {AppInfo.Version}";
    }

    private void OnOkClick(object? sender, RoutedEventArgs e) => Close();

    private void OnDimitrisClick(object? sender, RoutedEventArgs e) => Open("https://www.linkedin.com/in/dimitris-vlachopoulos/");

    private void OnAlexandrosClick(object? sender, RoutedEventArgs e) => Open("https://www.linkedin.com/in/alexandros-mata-186880222/");

    private void OnWebsiteClick(object? sender, RoutedEventArgs e) => Open("https://www.slang-lang.com");

    private async void Open(string url) => await Launcher.LaunchUriAsync(new Uri(url));
}
