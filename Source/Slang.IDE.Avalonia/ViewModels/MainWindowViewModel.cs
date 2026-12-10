namespace Slang.IDE.Avalonia.ViewModels;

public class MainWindowViewModel : ViewModelBase
{
    public MainWindowViewModel(string projectName, string projectFile)
    {
        ProjectName = projectName;
        ProjectFile = projectFile;
    }

    public string ProjectName { get; }
    public string ProjectFile { get; }

    public string Title => $"{ProjectName} - {AppInfo.Title}";

    public string Status => $"{ProjectFile}   |   Avalonia skeleton: editor and tools are not ported yet.";
}
