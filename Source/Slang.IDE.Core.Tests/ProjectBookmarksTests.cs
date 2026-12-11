using Slang.IDE.Core.Projects;
using Xunit;

namespace Slang.IDE.Core.Tests;

[Collection("Sessions")]
public class ProjectBookmarksTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "slang-tests-" + Guid.NewGuid().ToString("N"));
    private readonly Guid _file;

    public ProjectBookmarksTests()
    {
        TestEnvironment.EnsureCache();
        Directory.CreateDirectory(_root);
        var name = "Bm" + Guid.NewGuid().ToString("N")[..8];
        ProjectService.CreateProject(_root, name, TemplateCatalog.GetAll()[0]);
        ProjectService.OpenProject(ProjectValidation.ProjectFilePath(_root, name));
        _file = Sessions.SlangProject.Files.Single(f => f.Name == "main.slang").Id;
    }

    public void Dispose()
    {
        ProjectBookmarks.RemoveAll();
        try { Directory.Delete(_root, true); } catch { }
    }

    [Fact]
    public void SetLines_Adds_Removes_And_Keeps_Order()
    {
        ProjectBookmarks.SetLines(_file, new[] { 3, 1 });
        Assert.Equal(new[] { 1, 3 }, ProjectBookmarks.LoadAll().Select(b => b.Line));

        ProjectBookmarks.SetLines(_file, new[] { 3, 7 });
        Assert.Equal(new[] { 3, 7 }, ProjectBookmarks.LoadAll().Select(b => b.Line));
    }

    [Fact]
    public void RemoveAll_Clears_This_Project()
    {
        ProjectBookmarks.SetLines(_file, new[] { 1, 2 });
        ProjectBookmarks.RemoveAll();
        Assert.Empty(ProjectBookmarks.LoadAll());
    }

    [Fact]
    public void Entries_Know_Their_File_And_Have_A_Name()
    {
        ProjectBookmarks.SetLines(_file, new[] { 2 });
        var entry = Assert.Single(ProjectBookmarks.LoadAll());
        Assert.Equal(_file, entry.FileId);
        Assert.StartsWith("Bookmark", entry.Name);
        Assert.EndsWith("main.slang", entry.FilePath);
    }

    [Fact]
    public void Names_stay_unique_past_nine_bookmarks()
    {
        ProjectBookmarks.SetLines(_file, Enumerable.Range(1, 12));
        var names = ProjectBookmarks.LoadAll().Select(b => b.Name).ToList();
        Assert.Equal(12, names.Distinct().Count());
        Assert.Contains("Bookmark12", names);
    }
}
