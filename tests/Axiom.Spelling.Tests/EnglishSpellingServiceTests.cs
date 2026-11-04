using Axiom.Spelling;
using Xunit;

namespace Axiom.Spelling.Tests;

public sealed class EnglishSpellingServiceTests
{
    [Fact]
    public void EmbeddedDictionaryChecksInflectionsAndSuggestsCorrections()
    {
        var service = new EnglishSpellingService();
        Assert.True(service.Check("running"));
        Assert.False(service.Check("speling"));
        Assert.Contains("spelling", service.Suggest("speling"));
    }

    [Fact]
    public void ChecksOnlyValidProseRangesAndHonorsIgnoredWordsAndUrls()
    {
        const string source = "speling Axiom https://urltypooo.example\ncodeerrror";
        var ranges = new[] { (-1, 10), (0, source.IndexOf('\n')), (source.Length, 2) };
        var service = new EnglishSpellingService();
        var issue = Assert.Single(service.FindIssues(source, ranges, ["Axiom"]));
        Assert.Equal("speling", issue.Word);
        Assert.Equal(0, issue.Offset);
        Assert.Empty(service.FindIssues(source, ranges, ["Axiom", "speling"]));
    }

    [Fact]
    public void HonorsCancellationBeforeScanning()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() => new EnglishSpellingService().FindIssues("words", [(0, 5)], [], cancellation.Token));
    }
}
