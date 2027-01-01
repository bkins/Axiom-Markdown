using Axiom.Clipboard;
using Axiom.Infrastructure;
using Xunit;

namespace Axiom.Markdown.Tests;

public sealed class ClipboardLinkFormatterTests
{
    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("file:///C:/private.txt")]
    [InlineData("https://user:secret@example.org/")]
    [InlineData("https://example.org/\r\nunsafe")]
    public void UnsafeDestinationsAreNotOffered(string text) => Assert.Null(ClipboardLinkFormatter.TryFormat(text));

    [Fact]
    public void WebAddressBecomesAnEscapedMarkdownLink()
    {
        var formatted = ClipboardLinkFormatter.TryFormat("https://example.org/a[b]");
        Assert.NotNull(formatted);
        Assert.StartsWith("[https://example.org/a\\[b\\]](<https://example.org/", formatted);
        Assert.EndsWith(">)", formatted);
    }
}
