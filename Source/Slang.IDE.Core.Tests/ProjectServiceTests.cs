using Slang.IDE.Core.Projects;
using Xunit;

namespace Slang.IDE.Core.Tests;

[Collection("Sessions")]
public class ProjectServiceTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "slang-tests-" + Guid.NewGuid().ToString("N"));

    public ProjectServiceTests()
    {
        TestEnvironment.EnsureCache();
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, true); } catch { /* sqlite may still hold the file */ }
    }

    [Fact]
    public void TemplateCatalog_ContainsHelloSlang()
    {
        var templates = TemplateCatalog.GetAll();
        Assert.Contains(templates, t => t.Name == "Hello Slang" && t.Code.Contains("printer"));
    }

    [Fact]
    public void CreateProject_WritesTheExpectedLayout_AndCanBeReopened()
    {
        var name = "Demo" + Guid.NewGuid().ToString("N")[..8];
        var template = TemplateCatalog.GetAll()[0];
        var location = Path.Combine(_root, "projects");

        ProjectService.CreateProject(location, name, template);

        var projectFile = ProjectValidation.ProjectFilePath(location, name);
        Assert.True(File.Exists(projectFile));
        Assert.True(File.Exists(Path.Combine(location, name, "src", "main.slang")));
        Assert.Contains("printer", File.ReadAllText(Path.Combine(location, name, "src", "main.slang")));

        // Same layout as the WinForms IDE: relative paths with '/' separators
        ProjectService.OpenProject(projectFile);
        Assert.Equal(name, Sessions.SlangProject.Name);
        Assert.Contains(Sessions.SlangProject.Files, f => f.FilePath == $"{name}/src/main.slang");
        Assert.Equal(1, ProjectService.LoadRecent().Count(r => r.Name == name));
    }

    [Fact]
    public void LoadProject_RejectsAProjectFileThatWasMovedOutOfItsFolder()
    {
        var name = "Moved" + Guid.NewGuid().ToString("N")[..8];
        var location = Path.Combine(_root, "projects");
        ProjectService.CreateProject(location, name, TemplateCatalog.GetAll()[0]);

        var moved = Path.Combine(_root, name + ".slangproject");
        File.Copy(ProjectValidation.ProjectFilePath(location, name), moved);

        Assert.Throws<InvalidOperationException>(() => ProjectService.LoadProject(moved));
    }

    [Fact]
    public void UpdateProject_LeavesNoTempFileBehind()
    {
        var name = "Atomic" + Guid.NewGuid().ToString("N")[..8];
        var location = Path.Combine(_root, "projects");
        ProjectService.CreateProject(location, name, TemplateCatalog.GetAll()[0]);

        ProjectService.UpdateProject();

        Assert.Empty(Directory.GetFiles(Path.Combine(location, name), "*.tmp"));
    }
}
