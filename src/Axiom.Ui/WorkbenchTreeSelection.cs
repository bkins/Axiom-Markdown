using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace Axiom.Ui;

public sealed class WorkbenchTreeSelection<TNode> where TNode : class
{
    private readonly TreeView          _tree;
    private readonly Func<TNode, bool> _selectable;
    private readonly Func<bool>        _canChange;
    private TNode? _rangeAnchor;
    private TNode? _rangeEnd;

    public WorkbenchTreeSelection(TreeView tree, Func<TNode, bool> selectable, Func<bool> canChange)
    {
        ArgumentNullException.ThrowIfNull(tree);
        ArgumentNullException.ThrowIfNull(selectable);
        ArgumentNullException.ThrowIfNull(canChange);
        _tree       = tree;
        _selectable = selectable;
        _canChange  = canChange;
        tree.SelectionMode = SelectionMode.Multiple;
        tree.AddHandler(InputElement.KeyDownEvent, HandleKeyDown, RoutingStrategies.Tunnel);
        tree.AddHandler(InputElement.PointerPressedEvent, (_, _) => ResetRange(), RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    public void SelectContextTarget(TNode? node)
    {
        ResetRange();
        if (node is null) _tree.SelectedItems.Clear();
        else if (!_tree.SelectedItems.Contains(node)) _tree.SelectedItem = node;
    }

    private void HandleKeyDown(object? sender, KeyEventArgs eventArgs)
    {
        var toggle = eventArgs.KeyModifiers == KeyModifiers.Control && eventArgs.Key == Key.Space;
        var range = eventArgs.KeyModifiers == KeyModifiers.Shift && eventArgs.Key is Key.Up or Key.Down;
        if (!toggle && !range)
        {
            ResetRange();
            return;
        }
        if (!_canChange())
        {
            eventArgs.Handled = true;
            return;
        }
        var focused = Container(eventArgs.Source)?.DataContext as TNode;
        if (toggle && focused is not null && _selectable(focused))
        {
            ResetRange();
            eventArgs.Handled = true;
            if (_tree.SelectedItems.Contains(focused)) _tree.SelectedItems.Remove(focused);
            else _tree.SelectedItems.Add(focused);
            return;
        }
        if (!range) return;
        var visible = _tree.GetVisualDescendants().OfType<TreeViewItem>()
                           .Where(item => item.IsEffectivelyVisible && item.Bounds.Height > 0 && item.DataContext is TNode node && _selectable(node))
                           .OrderBy(item => item.TranslatePoint(default, _tree)?.Y ?? 0).ToArray();
        var current = _rangeEnd ?? focused ?? _tree.SelectedItem as TNode;
        var index = Array.FindIndex(visible, item => ReferenceEquals(item.DataContext, current));
        if (index < 0) return;
        eventArgs.Handled = true;
        _rangeAnchor ??= current;
        var next = Math.Clamp(index + (eventArgs.Key == Key.Down ? 1 : -1), 0, visible.Length - 1);
        _rangeEnd = (TNode)visible[next].DataContext!;
        var anchor = Array.FindIndex(visible, item => ReferenceEquals(item.DataContext, _rangeAnchor));
        if (anchor < 0) anchor = index;
        _tree.SelectedItems.Clear();
        for (var position = Math.Min(anchor, next); position <= Math.Max(anchor, next); position++) _tree.SelectedItems.Add(visible[position].DataContext!);
        visible[next].Focus();
        visible[next].BringIntoView();
    }

    private static TreeViewItem? Container(object? source)
    {
        return source is Control control ? control as TreeViewItem ?? control.GetVisualAncestors().OfType<TreeViewItem>().FirstOrDefault() : null;
    }

    private void ResetRange()
    {
        _rangeAnchor = _rangeEnd = null;
    }
}
