using CommunityToolkit.Mvvm.ComponentModel;
using Slang.IDE.Cache;

namespace Slang.IDE.Avalonia.ViewModels;

public partial class SplashViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _status = "Starting...";

    public string Version => AppInfo.Version;

    /// <summary>Does the start-up work and reports progress. Runs off the UI thread.</summary>
    public async Task InitializeAsync()
    {
        var started = DateTime.UtcNow;

        Status = "Preparing workspace...";
        await Task.Run(() => new Dblite().CreateModel());

        Status = "Loading recent projects...";
        await Task.Delay(250);

        // Never flash the splash for less than a moment, but do not wait 5 seconds like the old one.
        var remaining = TimeSpan.FromMilliseconds(1400) - (DateTime.UtcNow - started);
        if (remaining > TimeSpan.Zero)
        {
            await Task.Delay(remaining);
        }

        Status = "Ready";
    }
}
