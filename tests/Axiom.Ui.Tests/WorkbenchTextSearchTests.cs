using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchTextSearchTests
{
    [AvaloniaFact]
    public void EnterRoutesBackedActionsAndUnbackedCancelAndCloseStartHidden()
    {
        var panel = new WorkbenchTextSearchPanel();
        var searches = 0;
        var openings = 0;
        panel.SearchButton.Click += (_, _) => searches++;
        panel.OpenButton.Click += (_, _) => openings++;
        Assert.False(panel.CancelButton.IsVisible);
        Assert.False(panel.CloseButton.IsVisible);
        panel.Query.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
        Assert.Equal(1, searches);
        panel.SearchButton.IsEnabled = false;
        panel.Query.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
        Assert.Equal(1, searches);
        var result = new WorkbenchTextSearchRow("Nested/Notes.md", "saved passage", 12);
        panel.Results.ItemsSource = new[] { result };
        panel.Results.SelectedItem = result;
        panel.Results.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
        Assert.Equal(0, openings);
        panel.OpenButton.IsEnabled = true;
        panel.Results.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
        Assert.Equal(1, openings);
    }

    [AvaloniaFact]
    public void TypedResultsUseSharedPathExcerptAndLinePresentation()
    {
        var panel = new WorkbenchTextSearchPanel();
        panel.ConfigureResults<WorkbenchTextSearchRow>(row => row);
        var result = new WorkbenchTextSearchRow("Nested/Notes.md", "saved passage", 12);
        var view = panel.Results.ItemTemplate!.Build(result)!;
        Assert.Equal(new[] { "Nested/Notes.md", "saved passage", "Line 12" }, view.GetLogicalDescendants().OfType<TextBlock>().Select(block => block.Text));
    }
}
