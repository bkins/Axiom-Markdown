using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Axiom.Ui;

public static class WorkbenchTreeNavigation
{
    public static void Focus(TreeView tree)
    {
        var containers = tree.GetVisualDescendants().OfType<TreeViewItem>().ToArray();
        var selected = containers.FirstOrDefault(item => ReferenceEquals(item.DataContext, tree.SelectedItem));
        if ((selected ?? containers.FirstOrDefault()) is { } target && target.Focus()) return;
        tree.Focusable = true;
        tree.Focus();
    }

    public static bool ExpandAncestors<TNode>(IEnumerable<TNode>             nodes
                                            , TNode                          target
                                            , Func<TNode, IEnumerable<TNode>> children
                                            , Action<TNode>                   expand) where TNode : class
    {
        foreach (var node in nodes)
        {
            if (ReferenceEquals(node, target)) return true;
            if (!ExpandAncestors(children(node), target, children, expand)) continue;
            expand(node);
            return true;
        }
        return false;
    }

    public static void Reveal(TreeView tree, object target)
    {
        tree.SelectedItem = target;
        Dispatcher.UIThread.Post(() =>
        {
            if (!ReferenceEquals(tree.SelectedItem, target)) return;
            var container = tree.GetVisualDescendants().OfType<TreeViewItem>()
                                .FirstOrDefault(item => ReferenceEquals(item.DataContext, target));
            container?.BringIntoView();
        }, DispatcherPriority.Loaded);
    }
}
