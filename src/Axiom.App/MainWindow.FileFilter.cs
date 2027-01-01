using Avalonia.Controls;
using Axiom.Core;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private readonly Grid _folderFilterPanel = new() { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
    private readonly TextBlock _folderFilterStatus = new() { TextWrapping = Avalonia.Media.TextWrapping.Wrap };
    private WorkbenchFileFilter? _sharedFileFilter;
    private WorkbenchFileFilter FileFilter
    {
        get
        {
            return _sharedFileFilter ??= new(_folderFilter
                                          , _folderFilterPanel
                                          , _folderFilterStatus
                                          , () => WorkbenchTreeNavigation.Focus(_folderFiles));
        }
    }

    private void RevealActiveFolderDocument()
    {
        if (_folderFiles.SelectedItems.Count > 1) return;
        if (_folder is not { } root || Current?.Session.Path is not { } path || !WorkspacePathBoundary.Contains(root, path, true)) return;
        var relative = Path.GetRelativePath(root, path);
        var roots = _folderFiles.Items.OfType<WorkspaceTreeNode>().ToArray();
        if (FindFolderNode(roots, relative, true) is not { } target)
        {
            FileFilter.ShowHiddenDocument(relative);
            return;
        }
        WorkbenchTreeNavigation.ExpandAncestors(roots, target, node => node.Children, node => node.IsExpanded = true);
        WorkbenchTreeNavigation.Reveal(_folderFiles, target);
    }

    private static WorkspaceTreeNode? FindFolderNode(IEnumerable<WorkspaceTreeNode> nodes
                                                   , string                         relativePath
                                                   , bool                           isDocument)
    {
        foreach (var node in nodes)
        {
            if (node.IsFileSystemItem && node.IsDocument == isDocument && node.RelativePath.Equals(relativePath, WorkspacePathBoundary.Comparison)) return node;
            if (FindFolderNode(node.Children, relativePath, isDocument) is { } found) return found;
        }
        return null;
    }
}
