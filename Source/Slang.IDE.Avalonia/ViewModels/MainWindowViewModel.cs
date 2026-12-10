using System.Reflection;

namespace Slang.IDE.Avalonia.ViewModels;

public class MainWindowViewModel : ViewModelBase
{
    public string Title => $"Slang IDE | ALPHA {Version}";

    public string Status => "Avalonia skeleton: nothing is ported yet.";

    private static string Version =>
        Assembly.GetEntryAssembly()?.GetName().Version?.ToString() ?? "0.0.0";
}
