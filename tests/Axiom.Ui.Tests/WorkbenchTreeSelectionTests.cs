using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchTreeSelectionTests
{
    [AvaloniaFact]
    public void ShiftArrowExtendsAndContractsTheVisibleRangeAndControlSpaceTogglesFocus()
    {
        var tree = new TreeView { ItemsSource = new[] { "first", "second", "third" } };
        _ = new WorkbenchTreeSelection<string>(tree, _ => true, () => true);
        var window = new Window { Content = tree, Width = 300, Height = 300 };
        window.Show();
        try
        {
            window.UpdateLayout();
            var containers = tree.GetVisualDescendants().OfType<TreeViewItem>().ToArray();
            Assert.Equal(3, containers.Length);
            tree.SelectedItem = "first";
            containers[0].RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Down, KeyModifiers = KeyModifiers.Shift });
            Assert.Equal(new[] { "first", "second" }, tree.SelectedItems.Cast<string>());
            containers[1].RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Down, KeyModifiers = KeyModifiers.Shift });
            Assert.Equal(3, tree.SelectedItems.Count);
            containers[2].RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Up, KeyModifiers = KeyModifiers.Shift });
            Assert.Equal(new[] { "first", "second" }, tree.SelectedItems.Cast<string>());
            containers[0].RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Space, KeyModifiers = KeyModifiers.Control });
            Assert.Equal("second", Assert.Single(tree.SelectedItems));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ContextOnASelectedItemRetainsTheGroupAndBlankContextClearsIt()
    {
        var tree = new TreeView { ItemsSource = new[] { "first", "second" } };
        var selection = new WorkbenchTreeSelection<string>(tree, _ => true, () => true);
        tree.SelectedItems.Add("first");
        tree.SelectedItems.Add("second");
        selection.SelectContextTarget("first");
        Assert.Equal(2, tree.SelectedItems.Count);
        selection.SelectContextTarget(null);
        Assert.Empty(tree.SelectedItems);
    }
}
