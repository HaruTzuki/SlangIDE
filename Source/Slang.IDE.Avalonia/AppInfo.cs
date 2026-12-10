using System.Reflection;

namespace Slang.IDE.Avalonia;

public static class AppInfo
{
    public static string Version { get; } =
        Assembly.GetEntryAssembly()?.GetName().Version?.ToString() ?? "0.0.0";

    public static string Title => $"Slang IDE | ALPHA {Version}";
}
