using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchStructureTests
{
    [AvaloniaFact]
    public async Task StructureBrowsingRequiresSelectionAndReturnsTheHostsOriginalNode()
    {
        var nodes = new[] { new WorkbenchStructureRow("Task", "Retained task", 4, 3, 20, true) };
        var owner = new Window();
        owner.Show();
        try
        {
            var window = new WorkbenchStructureBrowserWindow<WorkbenchStructureRow>(nodes, node => node);
            var choice = window.ShowDialog<WorkbenchStructureRow?>(owner);
            Assert.False(window.NavigateButton.IsEnabled);
            window.Nodes.SelectedItem = nodes[0];
            Assert.True(window.NavigateButton.IsEnabled);
            window.NavigateButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Same(nodes[0], await choice);
            var empty = new WorkbenchStructureBrowserWindow<WorkbenchStructureRow>([], node => node);
            var closed = empty.ShowDialog<WorkbenchStructureRow?>(owner);
            Assert.False(empty.NavigateButton.IsEnabled);
            empty.CloseButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Null(await closed);
        }
        finally
        {
            owner.Close();
        }
    }

    [Fact]
    public void StructureLabelsPreservePositionsAndTaskStateWhileBoundingPreviewText()
    {
        var row = new WorkbenchStructureRow("Task", new string('x', 200), 4, 3, 200, false);
        Assert.StartsWith("Task · line 4, column 3 · 200 characters\n[ ] ", row.DisplayText);
        Assert.EndsWith(new string('x', 160), row.DisplayText);
        Assert.DoesNotContain(new string('x', 161), row.DisplayText);
    }

    [AvaloniaFact]
    public void OutlineRowsShareHierarchyAndKeepTheHostsTypedItems()
    {
        var list = new ListBox();
        WorkbenchOutlinePresentation.Apply<WorkbenchStructureRow>(list, row => row.Text, row => row.LineNumber);
        var heading = new WorkbenchStructureRow("Heading", "Nested heading", 3, 1, 20);
        var visual = (Grid)list.ItemTemplate!.Build(heading)!;
        Assert.Equal(24, visual.Margin.Left);
        Assert.Equal("H3", visual.GetLogicalDescendants().OfType<TextBlock>().First().Text);
        Assert.Equal("Nested heading", visual.GetLogicalDescendants().OfType<TextBlock>().Last().Text);
    }

    [AvaloniaFact]
    public void OutlineTemplateRendersRecycledNullItemWithoutThrowing()
    {
        var list = new ListBox();
        WorkbenchOutlinePresentation.Apply<WorkbenchStructureRow>(list, row => row.Text, row => row.LineNumber);

        var visual = Assert.IsType<TextBlock>(list.ItemTemplate!.Build(null!));

        Assert.Null(visual.Text);
    }
}
