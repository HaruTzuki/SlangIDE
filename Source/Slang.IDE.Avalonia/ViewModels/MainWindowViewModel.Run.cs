using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Slang.IDE.Avalonia.Services;
using Slang.IDE.Core;
using Slang.IDE.Core.Execution;
using Slang.IDE.Core.Projects;

namespace Slang.IDE.Avalonia.ViewModels;

// Run without debugging: saves everything, then runs main.slang through the Slang middleware.
public partial class MainWindowViewModel
{
    private RunHandle? _run;

    public bool IsRunning => _run is not null;
    public bool IsNotRunning => _run is null;

    private bool CanRun() => _run is null;
    private bool CanStop() => _run is not null;

    [RelayCommand(CanExecute = nameof(CanRun))]
    private async Task Run()
    {
        // The shallowest main.slang wins, so src/main.slang beats one in a sub folder.
        var mainFile = Sessions.SlangProject?.Files
            .Where(f => f.Name == "main.slang")
            .OrderBy(f => f.FilePath.Count(c => c == '/'))
            .FirstOrDefault(f => File.Exists(ProjectItems.GetFullPath(f.Id)));
        if (mainFile is null)
        {
            ShowOutputWindow();
            Output.WriteLine("The project has no main.slang file to run.", OutputViewModel.ErrorBrush);
            StatusMessage = "Nothing to run";
            return;
        }

        SaveAll();
        ShowOutputWindow();

        var availability = ToolLocator.Locate(AppContext.BaseDirectory, SettingsStore.Current.MiddlewarePath);
        if (!availability.IsAvailable)
        {
            Output.WriteLine(availability.Problem!, OutputViewModel.ErrorBrush);
            StatusMessage = "Cannot run: runtime not available";
            return;
        }

        var path = ProjectItems.GetFullPath(mainFile.Id);
        Output.WriteLine($"--- Running {ProjectName} ---");
        StatusMessage = "Running...";

        RunHandle handle;
        try
        {
            handle = new SlangRunner(availability.Spec!).Start(path, (line, isError) =>
                Output.WriteLine(line, isError ? OutputViewModel.ErrorBrush : OutputViewModel.SuccessBrush));
        }
        catch (Exception ex)
        {
            Output.WriteLine($"Could not start the program: {ex.Message}", OutputViewModel.ErrorBrush);
            StatusMessage = "Could not start";
            return;
        }

        SetRun(handle);
        var result = await handle.Completion;
        SetRun(null);

        var seconds = result.Elapsed.TotalSeconds.ToString("0.00");
        if (result.Stopped)
        {
            Output.WriteLine($"--- Stopped after {seconds}s ---", OutputViewModel.ErrorBrush);
            StatusMessage = "Stopped";
        }
        else if (result.ExitCode == 0)
        {
            Output.WriteLine($"--- Finished with exit code 0 in {seconds}s ---");
            StatusMessage = "Run completed";
        }
        else
        {
            Output.WriteLine($"--- Finished with exit code {result.ExitCode} in {seconds}s ---", OutputViewModel.ErrorBrush);
            StatusMessage = $"Run failed (exit code {result.ExitCode})";
        }
    }

    [RelayCommand(CanExecute = nameof(CanStop))]
    private void Stop() => _run?.Stop();

    /// <summary>Called when the window closes so no process outlives the IDE.</summary>
    public void StopRunning() => _run?.Stop();

    private void SetRun(RunHandle? handle)
    {
        _run = handle;
        OnPropertyChanged(nameof(IsRunning));
        OnPropertyChanged(nameof(IsNotRunning));
        RunCommand.NotifyCanExecuteChanged();
        StopCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanUseSelectedTab))]
    private void Cut() => SelectedTab?.Edit(EditAction.Cut);

    [RelayCommand(CanExecute = nameof(CanUseSelectedTab))]
    private void Copy() => SelectedTab?.Edit(EditAction.Copy);

    [RelayCommand(CanExecute = nameof(CanUseSelectedTab))]
    private void Paste() => SelectedTab?.Edit(EditAction.Paste);

    [RelayCommand(CanExecute = nameof(CanUseSelectedTab))]
    private void SelectAll() => SelectedTab?.Edit(EditAction.SelectAll);

    /// <summary>Replaces the old GUID generator tool: types a fresh GUID at the caret.</summary>
    [RelayCommand(CanExecute = nameof(CanUseSelectedTab))]
    private void InsertGuid()
    {
        if (SelectedTab is not { } tab)
        {
            return;
        }

        var guid = Guid.NewGuid().ToString();
        tab.Document.Replace(tab.SelectionStart, tab.SelectionLength, guid);
        tab.RequestFocus();
        StatusMessage = "Inserted a new GUID";
    }

    [RelayCommand]
    private async Task Preferences()
    {
        if (_dialogs is not null && await _dialogs.ShowPreferencesAsync())
        {
            StatusMessage = "Preferences saved";
        }
    }

    private void ShowOutputWindow() => ShowTool(0);
}
