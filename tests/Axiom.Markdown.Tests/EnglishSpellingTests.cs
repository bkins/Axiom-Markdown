using Axiom.Infrastructure;
using Xunit;

namespace Axiom.Markdown.Tests;

public sealed class EnglishSpellingTests
{
    [Fact]
    public void OfflineSpellingChecksProseAndSkipsCodeUrlsAndPersonalWords()
    {
        const string source = "speling Axiom https://urltypooo.example emailtypooo@example.com\n\n`codetypooo` [link](https://destinationtypooo.example)\n\n```cs\nfencedtypooo\n```";
        var service = new EnglishSpellingService();
        Assert.True(service.Check("running"));
        Assert.Contains("spelling", service.Suggest("speling"));
        var issue = Assert.Single(service.FindIssues(source, ["Axiom"]));
        Assert.Equal("speling", issue.Word);
        Assert.Equal(0, issue.Offset);
        Assert.Empty(service.FindIssues(source, ["Axiom", "speling"]));
    }
}
