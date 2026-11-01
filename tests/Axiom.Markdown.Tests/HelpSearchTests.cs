using Axiom.Core;
using Xunit;

namespace Axiom.Markdown.Tests;

public sealed class HelpSearchTests
{
    [Fact]
    public void OfflineSearchFindsBodyTextAndKeepsItsHeadingFragment()
    {
        const string guide = "# Markdown guide\n\n## Draft recovery\n\nKeep your unsaved changes.\n\n## Settings\n\nChoose a theme.\n";
        var match = Assert.Single(new HelpSearchService().Search(guide, "UNSAVED"));
        Assert.Equal("Draft recovery", match.Topic);
        Assert.Equal("draft-recovery", match.Fragment);
        Assert.Contains("unsaved changes", match.Excerpt);
        Assert.Empty(new HelpSearchService().Search(guide, "   "));
        Assert.Empty(new HelpSearchService().Search(guide, "absent"));
    }
}
