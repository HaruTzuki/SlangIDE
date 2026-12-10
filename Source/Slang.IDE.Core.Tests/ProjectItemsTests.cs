using Slang.IDE.Core.Projects;
using Xunit;

namespace Slang.IDE.Core.Tests;

[Collection("Sessions")]
public class ProjectItemsTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "slang-tests-" + Guid.NewGuid().ToString("N"));
    private readonly string _projectDir;

    public ProjectItemsTests()
    {
        TestEnvironment.EnsureCache();
        Directory.CreateDirectory(_root);
        ProjectService.CreateProject(Path.Combine(_root, "p"), "Demo", TemplateCatalog.GetAll()[0]);
        ProjectService.OpenProject(ProjectValidation.ProjectFilePath(Path.Combine(_root, "p"), "Demo"));
        _projectDir = Path.Combine(_root, "p", "Demo");
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, true); } catch { }
    }

    private static Guid Src => ProjectItems.Children(ProjectItems.RootId).Single(f => f.Name == "src").Id;

    private static SlangProject Reloaded()
    {
        var json = File.ReadAllText(Path.Combine(Sessions.ProjectPath, Sessions.SlangProject.FilePath, "Demo.slangproject"));
        return Newtonsoft.Json.JsonConvert.DeserializeObject<SlangProject>(json)!;
    }

    [Fact]
    public void AddFile_CreatesTheFile_AddsExtension_AndPersists()
    {
        var item = ProjectItems.AddFile(Src, "utils");

        Assert.Equal("utils.slang", item.Name);
        Assert.Equal("Demo/src/utils.slang", item.FilePath);
        Assert.True(File.Exists(Path.Combine(_projectDir, "src", "utils.slang")));
        Assert.Contains(Reloaded().Files, f => f.Id == item.Id && f.FilePath == "Demo/src/utils.slang");
    }

    [Fact]
    public void AddFolder_And_AddFileInsideIt()
    {
        var folder = ProjectItems.AddFolder(ProjectItems.RootId, "lib");
        var file = ProjectItems.AddFile(folder.Id, "a.slang");

        Assert.True(Directory.Exists(Path.Combine(_projectDir, "lib")));
        Assert.Equal("Demo/lib/a.slang", file.FilePath);
        Assert.Equal(folder.Id, file.ParentId);
    }

    [Fact]
    public void Add_Duplicate_Invalid_OrInsideFile_Throws()
    {
        ProjectItems.AddFile(Src, "dup.slang");
        Assert.Throws<InvalidOperationException>(() => ProjectItems.AddFile(Src, "dup.slang"));
        Assert.Throws<InvalidOperationException>(() => ProjectItems.AddFile(Src, "bad/name"));
        Assert.Throws<InvalidOperationException>(() => ProjectItems.AddFolder(Src, ""));

        var main = ProjectItems.Children(Src).Single(f => f.Name == "main.slang");
        Assert.Throws<InvalidOperationException>(() => ProjectItems.AddFile(main.Id, "x"));
    }

    [Fact]
    public void Rename_File_MovesItOnDisk()
    {
        var main = ProjectItems.Children(Src).Single(f => f.Name == "main.slang");

        ProjectItems.Rename(main.Id, "start");

        Assert.False(File.Exists(Path.Combine(_projectDir, "src", "main.slang")));
        Assert.True(File.Exists(Path.Combine(_projectDir, "src", "start.slang")));
        Assert.Equal("Demo/src/start.slang", ProjectItems.Find(main.Id)!.FilePath);
    }

    [Fact]
    public void Rename_Folder_UpdatesAllChildren()
    {
        var src = Src;
        ProjectItems.Rename(src, "source");

        var main = ProjectItems.Children(src).Single();
        Assert.Equal("Demo/source/main.slang", main.FilePath);
        Assert.True(File.Exists(Path.Combine(_projectDir, "source", "main.slang")));
        Assert.Equal("Demo/source/main.slang", Reloaded().Files.Single(f => f.Id == main.Id).FilePath);
    }

    [Fact]
    public void Rename_ToExistingName_Throws()
    {
        var other = ProjectItems.AddFile(Src, "other.slang");
        Assert.Throws<InvalidOperationException>(() => ProjectItems.Rename(other.Id, "main.slang"));
    }

    [Fact]
    public void Delete_Folder_RemovesItsContent_FromDiskAndProject()
    {
        var folder = ProjectItems.AddFolder(ProjectItems.RootId, "lib");
        var file = ProjectItems.AddFile(folder.Id, "a.slang");

        ProjectItems.Delete(folder.Id);

        Assert.False(Directory.Exists(Path.Combine(_projectDir, "lib")));
        Assert.Null(ProjectItems.Find(folder.Id));
        Assert.Null(ProjectItems.Find(file.Id));
        Assert.DoesNotContain(Reloaded().Files, f => f.Id == folder.Id || f.Id == file.Id);
    }

    [Fact]
    public void Root_CannotBeRenamedOrDeleted()
    {
        Assert.Throws<InvalidOperationException>(() => ProjectItems.Delete(ProjectItems.RootId));
        Assert.Throws<InvalidOperationException>(() => ProjectItems.Rename(ProjectItems.RootId, "x"));
    }
}
