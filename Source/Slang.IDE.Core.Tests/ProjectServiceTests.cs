using Slang.IDE.Cache;
using Slang.IDE.Core.Projects;
using Xunit;

namespace Slang.IDE.Core.Tests;

public class ProjectServiceTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "slang-tests-" + Guid.NewGuid().ToString("N"));

    public ProjectServiceTests()
    {
        Directory.CreateDirectory(_root);
        CacheLocation.Configure(Path.Combine(_root, "cache"));
        new Dblite().CreateModel();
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
        var template = TemplateCatalog.GetAll()[0];
        var location = Path.Combine(_root, "projects");

        ProjectService.CreateProject(location, "Demo", template);

        var projectFile = ProjectValidation.ProjectFilePath(location, "Demo");
        Assert.True(File.Exists(projectFile));
        Assert.True(File.Exists(Path.Combine(location, "Demo", "src", "main.slang")));
        Assert.Contains("printer", File.ReadAllText(Path.Combine(location, "Demo", "src", "main.slang")));

        // Same layout as the WinForms IDE: relative paths with '/' separators
        ProjectService.OpenProject(projectFile);
        Assert.Equal("Demo", Sessions.SlangProject.Name);
        Assert.Contains(Sessions.SlangProject.Files, f => f.FilePath == "Demo/src/main.slang");
        Assert.Equal(1, ProjectService.LoadRecent().Count(r => r.Name == "Demo"));
    }
}
