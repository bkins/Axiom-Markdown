using Axiom.Core;
using Axiom.Infrastructure;
using Xunit;

namespace Axiom.Markdown.Tests;

public sealed class PreviewPreferencesTests
{
    [Theory]
    [InlineData("first\nsecond")]
    [InlineData("first\r\nsecond")]
    public void SanitizedPreviewUsesAnnotationAndLineBreakChoicesWithoutChangingSource(string source)
    {
        var renderer = new MarkdownPreviewService();
        var shown = renderer.RenderWithReport(source, null, AppearancePreference.Light, null, "fixture"
                                            , showLineNumbers: true, showNavigation: true, preserveLineBreaks: true);
        Assert.Contains("class=\"source-navigation\"", shown.Html);
        Assert.Contains("Go to editor · Line 1", shown.Html);
        Assert.Contains("<br", shown.Html);
        var hidden = renderer.RenderWithReport(source, null, AppearancePreference.Light, null, "fixture"
                                             , showLineNumbers: true, showNavigation: false, preserveLineBreaks: false);
        Assert.DoesNotContain("class=\"source-navigation\"", hidden.Html);
        Assert.DoesNotContain("Go to editor · Line", hidden.Html);
        Assert.DoesNotContain("<br", hidden.Html);
    }

    [Fact]
    public void PreviewPreferencesRoundTripAndOldRecordsKeepExistingDefaults()
    {
        var root = Path.Combine(Path.GetTempPath(), "AxiomPreviewPreferences-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var store = new EditorPreferencesStore(root);
            File.WriteAllText(Path.Combine(root, "editor.json"), "{}");
            var defaults = store.Load();
            Assert.True(defaults.ShowPreviewNavigation);
            Assert.False(defaults.ShowPreviewLineNumbers);
            Assert.True(defaults.PreserveLineBreaks);
            var changed = defaults with
                          {
                              ShowPreviewNavigation  = false
                            , ShowPreviewLineNumbers = true
                            , PreserveLineBreaks     = false
                          };
            store.Save(changed);
            Assert.Equal(changed, store.Load());
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }
}
