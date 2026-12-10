using MyManager;

namespace MyManager.Tests;

public sealed class AppNameMatcherTests
{
    [Fact]
    public void Exact_match_wins_over_a_longer_substring_match()
    {
        var installed = new[]
        {
            Application("Stub App Helper"),
            Application("Stub App"),
        };

        var matches = AppNameMatcher.Find(installed, "Stub App", allowSubstring: true);

        Assert.Equal("Stub App", Assert.Single(matches).DisplayName);
    }

    [Fact]
    public void Unique_substring_match_is_returned_when_allowed()
    {
        var installed = new[] { Application("Notepad++"), Application("7-Zip") };

        var matches = AppNameMatcher.Find(installed, "note", allowSubstring: true);

        Assert.Equal("Notepad++", Assert.Single(matches).DisplayName);
    }

    [Fact]
    public void Substring_match_is_ignored_without_allow_substring()
    {
        var installed = new[] { Application("Notepad++") };

        Assert.Empty(AppNameMatcher.Find(installed, "note", allowSubstring: false));
    }

    [Fact]
    public void Ambiguous_substring_returns_every_match()
    {
        var installed = new[] { Application("Stub App"), Application("Stub App Helper") };

        var matches = AppNameMatcher.Find(installed, "Stub", allowSubstring: true);

        Assert.Equal(2, matches.Count);
    }

    [Fact]
    public void Matching_ignores_case()
    {
        var installed = new[] { Application("Notepad++") };

        Assert.Single(AppNameMatcher.Find(installed, "notepad++", allowSubstring: false));
    }

    [Fact]
    public void No_match_returns_an_empty_list()
    {
        var installed = new[] { Application("Notepad++") };

        Assert.Empty(AppNameMatcher.Find(installed, "Visual Studio", allowSubstring: true));
    }

    private static BcuApplication Application(string displayName) =>
        new(displayName, "Publisher", "1.0");
}
