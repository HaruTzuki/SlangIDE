using Slang.IDE.Core.Projects;
using Xunit;

namespace Slang.IDE.Core.Tests;

[Collection("Sessions")]
public class ProjectValidationTests
{
    [Theory]
    [InlineData("MyProject")]
    [InlineData("my project 2")]
    [InlineData("Καλημέρα")]
    [InlineData("a.b")]
    public void ValidNames_AreAccepted(string name) => Assert.Null(ProjectValidation.ValidateName(name));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("a/b")]
    [InlineData("a\\b")]
    [InlineData("a:b")]
    [InlineData("what?")]
    [InlineData("trailing.")]
    [InlineData("trailing ")]
    [InlineData("CON")]
    [InlineData("nul.txt")]
    public void InvalidNames_AreRejected(string name) => Assert.NotNull(ProjectValidation.ValidateName(name));

    [Fact]
    public void TooLongName_IsRejected() => Assert.NotNull(ProjectValidation.ValidateName(new string('a', 101)));

    [Fact]
    public void Location_MustBeAbsoluteAndNotEmpty()
    {
        Assert.NotNull(ProjectValidation.ValidateLocation("", "p"));
        Assert.NotNull(ProjectValidation.ValidateLocation("relative/path", "p"));
    }

    [Fact]
    public void Location_ExistingNonEmptyTarget_IsRejected()
    {
        var root = Path.Combine(Path.GetTempPath(), "slang-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "p"));
        try
        {
            Assert.Null(ProjectValidation.ValidateLocation(root, "p"));            // empty folder is fine
            File.WriteAllText(Path.Combine(root, "p", "x.txt"), "x");
            Assert.NotNull(ProjectValidation.ValidateLocation(root, "p"));         // non-empty is not
            Assert.Null(ProjectValidation.ValidateLocation(root, "other"));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }
}
