using Xunit;

namespace Axiom.Templates.Tests;

public sealed class PlainTemplateExpansionTests
{
    [Fact]
    public void ExpandsOnceAndRemovesOnlyTheSourceIdentityLine()
    {
        var template = "<!-- source identity -->\r\n# {{title}}\n{{date}}\n";
        var result = PlainTemplateExpansion.Expand(template, "Literal {{date}}", new DateOnly(2026, 11, 4)
                                                  , source => source.StartsWith("<!-- source identity -->", StringComparison.Ordinal));
        Assert.Equal("# Literal {{date}}\n2026-11-04\n", result);
        Assert.StartsWith("<!-- source identity -->", template);
    }

    [Fact]
    public void PlainTemplatesStayUnenrolledAndMultilineTitlesAreRejected()
    {
        Assert.Equal("# Name", PlainTemplateExpansion.Expand("# {{title}}", "Name", new DateOnly(2026, 11, 4), _ => false));
        Assert.Throws<ArgumentException>(() => PlainTemplateExpansion.Expand("text", "bad\ntitle", new DateOnly(2026, 11, 4), _ => false));
    }

    [Fact]
    public void ExpandedTextIsBounded()
    {
        var template = new string('x', PlainTemplateExpansion.MaximumExpandedCharacters + 1);
        Assert.Throws<ArgumentException>(() => PlainTemplateExpansion.Expand(template, "Title", DateOnly.FromDateTime(DateTime.Today), _ => false));
    }
}
