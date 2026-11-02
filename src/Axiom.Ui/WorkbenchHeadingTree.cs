namespace Axiom.Ui;

public static class WorkbenchHeadingTree
{
    public static IReadOnlyList<TNode> Build<TEntry, TNode>(IEnumerable<TEntry> entries
                                                          , Func<TEntry, int>   level
                                                          , Func<TEntry, TNode> create
                                                          , Action<TNode, TNode> addChild)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(level);
        ArgumentNullException.ThrowIfNull(create);
        ArgumentNullException.ThrowIfNull(addChild);
        var roots = new List<TNode>();
        var parents = new Stack<(int Level, TNode Node)>();
        foreach (var entry in entries)
        {
            var depth = level(entry);
            if (depth is < 1 or > 6) throw new ArgumentException("Heading levels must be between H1 and H6.", nameof(entries));
            var node = create(entry);
            while (parents.TryPeek(out var parent) && parent.Level >= depth) parents.Pop();
            if (parents.TryPeek(out var ancestor)) addChild(ancestor.Node, node);
            else roots.Add(node);
            parents.Push((depth, node));
        }
        return roots;
    }
}
