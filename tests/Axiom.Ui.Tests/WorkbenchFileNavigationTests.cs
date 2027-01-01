using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchFileNavigationTests
{
    [AvaloniaFact]
    public void HideAndEscapeRetainQueryWhileClearIsExplicitAndFocusReturnsToNavigator()
    {
        var query = new TextBox { Text = "Report" };
        var panel = new StackPanel { Children = { query } };
        var status = new TextBlock();
        var tree = new TreeView();
        var focusReturns = 0;
        var owner = new Window { Content = new StackPanel { Children = { panel, status, tree } } };
        var filter = new WorkbenchFileFilter(query, panel, status, () =>
        {
            focusReturns++;
            WorkbenchTreeNavigation.Focus(tree);
        });
        owner.Show();
        try
        {
            filter.Show();
            Assert.True(query.IsKeyboardFocusWithin);
            filter.UpdateStatus(2);
            filter.Toggle();
            Assert.False(panel.IsVisible);
            Assert.Equal("Report", query.Text);
            Assert.True(status.IsVisible);
            Assert.Contains("2 matching documents", status.Text);
            Assert.Equal(1, focusReturns);
            Assert.True(tree.IsKeyboardFocusWithin);
            filter.Show();
            var escape = new KeyEventArgs { Key = Key.Escape };
            filter.HandleKeyDown(escape);
            Assert.True(escape.Handled);
            Assert.False(panel.IsVisible);
            Assert.Equal("Report", query.Text);
            filter.ShowHiddenDocument("Other.md");
            Assert.Contains("Other.md", status.Text);
            filter.Clear();
            filter.UpdateStatus(5);
            Assert.Equal("", query.Text);
            Assert.False(status.IsVisible);
        }
        finally
        {
            owner.Close();
        }
    }

    [AvaloniaFact]
    public void AncestorExpansionUsesCapturedIdentityAndRevealRetainsTypingFocus()
    {
        var root = new TreeViewItem { Header = "root" };
        var branch = new TreeViewItem { Header = "branch" };
        var target = new TreeViewItem { Header = "file" };
        var unrelated = new TreeViewItem { Header = "other" };
        root.Items.Add(branch);
        branch.Items.Add(target);
        var tree = new TreeView { ItemsSource = new[] { root, unrelated } };
        var editor = new TextBox { Text = "unsaved text" };
        var owner = new Window { Content = new StackPanel { Children = { editor, tree } } };
        owner.Show();
        try
        {
            editor.Focus();
            Assert.True(WorkbenchTreeNavigation.ExpandAncestors(new[] { root, unrelated }, target
                , node => node.Items.OfType<TreeViewItem>(), node => node.IsExpanded = true));
            Assert.True(root.IsExpanded);
            Assert.True(branch.IsExpanded);
            Assert.False(unrelated.IsExpanded);
            WorkbenchTreeNavigation.Reveal(tree, target);
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Assert.Same(target, tree.SelectedItem);
            Assert.True(editor.IsKeyboardFocusWithin);
            Assert.Equal("unsaved text", editor.Text);
            Assert.False(WorkbenchTreeNavigation.ExpandAncestors(new[] { root }, new TreeViewItem()
                , node => node.Items.OfType<TreeViewItem>(), node => node.IsExpanded = true));
        }
        finally
        {
            owner.Close();
        }
    }
}
