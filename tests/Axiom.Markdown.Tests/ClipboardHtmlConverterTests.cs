using Axiom.Core;
using Axiom.Infrastructure;
using Xunit;

namespace Axiom.Markdown.Tests;

[Collection("Image feature policy")]
public sealed class ClipboardHtmlConverterTests : IDisposable
{
    private readonly IReadOnlyDictionary<OptionalFeature, FeatureDecision> _previous;

    public ClipboardHtmlConverterTests()
    {
        _previous = Enum.GetValues<OptionalFeature>().ToDictionary(feature => feature, FeatureAccess.Evaluate);
        FeatureAccess.Initialize(_ => new(true, "Allowed in isolated clipboard tests."));
    }

    [Fact]
    public async Task ConvertsFormattingWhileOmittingActiveContentAndUnsafeDestinations()
    {
        const string html = "<p>Hello <strong>world</strong> <a href='https://example.org/a'>site</a> <a href='file:///C:/private.txt'>private</a><script>danger()</script><img src='file:///C:/secret.png' alt='picture'></p>";
        var result = await new ClipboardHtmlConverter().ConvertAsync(html);
        Assert.Contains("**world**", result.Markdown);
        Assert.Contains("https://example.org/a", result.Markdown);
        Assert.Contains("private", result.Markdown);
        Assert.Contains("picture", result.Markdown);
        Assert.DoesNotContain("file:", result.Markdown);
        Assert.DoesNotContain("danger()", result.Markdown);
        Assert.NotEmpty(result.Warnings);
    }

    [Fact]
    public async Task RejectsOversizedAndPolicyDeniedInput()
    {
        await Assert.ThrowsAsync<IOException>(() => new ClipboardHtmlConverter().ConvertAsync(new string('a', DocumentImportService.MaximumInputBytes + 1)));
        FeatureAccess.Initialize(_ => new(false, "Denied in isolated clipboard test."));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => new ClipboardHtmlConverter().ConvertAsync("<p>test</p>"));
    }

    public void Dispose() => FeatureAccess.Initialize(feature => _previous[feature]);
}
