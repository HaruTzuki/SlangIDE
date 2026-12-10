using Slang.IDE.Core.Settings;
using Xunit;

namespace Slang.IDE.Core.Tests;

public class UserSettingsTests
{
    private static string NewPath() => Path.Combine(Path.GetTempPath(), "slangset-" + Guid.NewGuid().ToString("N"), "sub", "settings.json");

    [Fact]
    public void Missing_File_Gives_Defaults()
    {
        var s = UserSettings.Load(NewPath());
        Assert.Equal("Cascadia Mono", s.EditorFontFamily);
        Assert.Equal(10, s.EditorFontSize);
        Assert.True(s.EditorBold);
        Assert.False(s.EditorItalic);
        Assert.Equal("", s.MiddlewarePath);
    }

    [Fact]
    public void Save_Creates_Folder_And_Roundtrips()
    {
        var path = NewPath();
        new UserSettings { EditorFontFamily = "Consolas", EditorFontSize = 16, EditorBold = false, EditorItalic = true, MiddlewarePath = "/opt/smc" }.Save(path);
        var s = UserSettings.Load(path);
        Assert.Equal("Consolas", s.EditorFontFamily);
        Assert.Equal(16, s.EditorFontSize);
        Assert.False(s.EditorBold);
        Assert.True(s.EditorItalic);
        Assert.Equal("/opt/smc", s.MiddlewarePath);
        Assert.False(File.Exists(path + ".tmp"));
    }

    [Fact]
    public void Damaged_File_Gives_Defaults()
    {
        var path = NewPath();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "{ not json");
        Assert.Equal(10, UserSettings.Load(path).EditorFontSize);
    }

    [Fact]
    public void Out_Of_Range_Values_Are_Clamped_And_Missing_Keys_Keep_Defaults()
    {
        var path = NewPath();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "{\"EditorFontSize\": 500, \"EditorFontFamily\": \"  \"}");
        var s = UserSettings.Load(path);
        Assert.Equal(UserSettings.MaxFontSize, s.EditorFontSize);
        Assert.Equal("Cascadia Mono", s.EditorFontFamily);
        Assert.True(s.EditorBold);
    }

    [Fact]
    public void Works_From_Any_Working_Directory()
    {
        var path = NewPath();
        var old = Directory.GetCurrentDirectory();
        try
        {
            Directory.SetCurrentDirectory(Path.GetTempPath());
            new UserSettings { EditorFontSize = 14 }.Save(path);
            Assert.Equal(14, UserSettings.Load(path).EditorFontSize);
        }
        finally { Directory.SetCurrentDirectory(old); }
    }
}
