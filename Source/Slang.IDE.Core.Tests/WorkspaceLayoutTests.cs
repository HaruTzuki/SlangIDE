using Slang.IDE.Core.Layout;
using Xunit;

namespace Slang.IDE.Core.Tests;

public class WorkspaceLayoutTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "slang-layout-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch { }
    }

    [Fact]
    public void Missing_File_Gives_Defaults()
    {
        var layout = WorkspaceLayout.Load(Path.Combine(_dir, "none.json"));
        Assert.True(layout.ExplorerVisible);
        Assert.False(layout.ToolsVisible);
    }

    [Fact]
    public void Save_Then_Load_Round_Trips()
    {
        var path = Path.Combine(_dir, "sub", "layout.json");
        new WorkspaceLayout { ExplorerVisible = false, ExplorerWidth = 333, ToolsVisible = true, ToolsHeight = 250, SelectedTool = 1 }.Save(path);

        var loaded = WorkspaceLayout.Load(path);
        Assert.False(loaded.ExplorerVisible);
        Assert.Equal(333, loaded.ExplorerWidth);
        Assert.True(loaded.ToolsVisible);
        Assert.Equal(250, loaded.ToolsHeight);
        Assert.Equal(1, loaded.SelectedTool);
    }

    [Fact]
    public void Broken_File_Gives_Defaults()
    {
        Directory.CreateDirectory(_dir);
        var path = Path.Combine(_dir, "layout.json");
        File.WriteAllText(path, "{ not json");
        Assert.Equal(260, WorkspaceLayout.Load(path).ExplorerWidth);
    }

    [Fact]
    public void Absurd_Sizes_Are_Clamped()
    {
        var path = Path.Combine(_dir, "layout.json");
        new WorkspaceLayout { ExplorerWidth = 5, ToolsHeight = 99999, SelectedTool = 9 }.Save(path);

        var loaded = WorkspaceLayout.Load(path);
        Assert.Equal(WorkspaceLayout.MinSize, loaded.ExplorerWidth);
        Assert.Equal(1200, loaded.ToolsHeight);
        Assert.Equal(2, loaded.SelectedTool);
    }
}
