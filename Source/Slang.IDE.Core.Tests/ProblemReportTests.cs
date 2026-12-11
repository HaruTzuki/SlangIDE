using Slang.IDE.Core.Diagnostics;
using Xunit;

namespace Slang.IDE.Core.Tests;

public class ProblemReportTests
{
    [Fact]
    public void Redact_removes_home_user_and_machine_but_keeps_the_rest()
    {
        var text = @"at Foo() in C:\Users\Haru\src\a.cs:line 5 on DESKTOP-9X by Haru, /home/haru/x";
        var result = ProblemReport.Redact(text, @"C:\Users\Haru", "Haru", "DESKTOP-9X");

        Assert.Equal(@"at Foo() in <home>\src\a.cs:line 5 on <machine> by <user>, /home/<user>/x", result);
    }

    [Fact]
    public void Redact_ignores_names_inside_other_words()
    {
        Assert.Equal("Harusame <user>", ProblemReport.Redact("Harusame Haru", "", "Haru", ""));
    }

    [Fact]
    public void BuildUrl_stays_short_and_hides_private_values()
    {
        var trace = string.Join("\n", Enumerable.Repeat(@"at X in C:\Users\Haru\a.cs:line 1", 2000));
        var url = ProblemReport.BuildUrl("1.0", "Windows 11", ".NET 10", trace, @"C:\Users\Haru", "Haru", "PC1");

        Assert.StartsWith(ProblemReport.NewIssueUrl, url);
        Assert.True(url.Length < 8000);
        Assert.DoesNotContain("Haru", Uri.UnescapeDataString(url[ProblemReport.NewIssueUrl.Length..]));
    }

    [Fact]
    public void BuildUrl_works_without_a_crash()
    {
        var url = ProblemReport.BuildUrl("1.0", "Linux", ".NET 10", null, "/home/a", "a", "pc");
        Assert.DoesNotContain("Crash report", Uri.UnescapeDataString(url));
    }
}
