using MyManager;

namespace MyManager.Tests;

public sealed class BcuApplicationListTests
{
    [Fact]
    public void Parses_display_name_version_and_publisher()
    {
        const string json = """
            [
              {
                "DisplayName": "  Notepad++  ",
                "DisplayVersion": "8.6.9",
                "Publisher": "Notepad++ Team",
                "UnknownProperty": "ignored"
              }
            ]
            """;

        var applications = BcuApplicationList.Parse(json);

        var application = Assert.Single(applications);
        Assert.Equal("Notepad++", application.DisplayName);
        Assert.Equal("8.6.9", application.DisplayVersion);
        Assert.Equal("Notepad++ Team", application.Publisher);
    }

    [Fact]
    public void Drops_entries_without_a_display_name()
    {
        const string json = """
            [
              { "DisplayName": "   ", "Publisher": "orphan" },
              { "Publisher": "missing name" },
              { "DisplayName": "Real App" }
            ]
            """;

        var applications = BcuApplicationList.Parse(json);

        Assert.Equal("Real App", Assert.Single(applications).DisplayName);
    }

    [Fact]
    public void Accepts_case_insensitive_property_names()
    {
        const string json = """[ { "displayname": "Lower Case App" } ]""";

        Assert.Equal("Lower Case App", Assert.Single(BcuApplicationList.Parse(json)).DisplayName);
    }

    [Fact]
    public void Null_document_is_an_empty_list()
    {
        Assert.Empty(BcuApplicationList.Parse("null"));
    }

    [Fact]
    public void Empty_array_is_an_empty_list()
    {
        Assert.Empty(BcuApplicationList.Parse("[]"));
    }

    [Fact]
    public void Invalid_json_uses_the_failure_exit_code()
    {
        var ex = Assert.Throws<AppException>(() => BcuApplicationList.Parse("not json"));

        Assert.Equal(ExitCodes.Failure, ex.ExitCode);
        Assert.Contains("could not be read", ex.Message);
    }

    [Fact]
    public void Non_json_output_names_the_required_bcu_version()
    {
        var ex = Assert.Throws<AppException>(
            () => BcuApplicationList.Parse("Display Name                            Version"));

        Assert.Contains("6.3", ex.Message);
    }
}
