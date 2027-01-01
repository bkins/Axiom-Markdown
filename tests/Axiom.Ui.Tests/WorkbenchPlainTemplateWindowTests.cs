using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchPlainTemplateWindowTests
{
    [AvaloniaFact]
    public void TitleChangesRefreshReviewAndInvalidTitlesCannotBeAccepted()
    {
        var window = new WorkbenchPlainTemplateWindow("weekly.md", "# {{title}}", "Weekly", title => "# " + title);
        Assert.True(window.CreateButton.IsEnabled);
        Assert.Equal("# Weekly", window.Preview.Text);
        window.TitleField.Text = "Changed";
        Assert.Equal("# Changed", window.ExpandedText);
        window.TitleField.Text = " ";
        Assert.False(window.CreateButton.IsEnabled);
        Assert.Empty(window.ExpandedText);
        Assert.Contains("non-empty", window.Validation.Text);
    }

    [AvaloniaFact]
    public void PreviewIsReadOnlyAndOnlyTheVisiblePreviewIsTruncated()
    {
        var expanded = new string('x', 160001);
        var window = new WorkbenchPlainTemplateWindow("large.md", "", "Title", _ => expanded);
        Assert.True(window.Preview.IsReadOnly);
        Assert.Equal(160000, window.Preview.Text!.Length);
        Assert.Equal(expanded, window.ExpandedText);
        Assert.Contains("complete expanded text", window.Validation.Text);
    }
}
