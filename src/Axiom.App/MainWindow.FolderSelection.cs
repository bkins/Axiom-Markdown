using Avalonia.Automation;
using Avalonia.Controls;
using Axiom.Core;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private WorkbenchTreeSelection<WorkspaceTreeNode> _folderSelectionInput = null!;
    private readonly TextBlock _folderSelectionCount = new() { Text = "0 selected", FontSize = 12, Opacity = 0.7 };
    private bool _restoringFolderSelection;

    private void InitializeFolderSelection()
    {
        _folderSelectionInput = new WorkbenchTreeSelection<WorkspaceTreeNode>(_folderFiles, node => node.IsFileSystemItem, () => !_busy && !_closing);
        AutomationProperties.SetName(_folderSelectionCount, "0 selected workspace items");
        ToolTip.SetTip(_folderSelectionCount, "Top-level selected items; selected folders include their descendants.");
        _folderFiles.SelectionChanged += (_, _) =>
        {
            if (!_restoringFolderSelection) RefreshFolderSelection();
        };
    }

    private void SelectFolderContextTarget(WorkspaceTreeNode? node)
    {
        _folderSelectionInput.SelectContextTarget(node);
        RefreshFolderSelection();
    }

    private WorkspaceTreeNode[] SelectedFolderItems()
    {
        if (_folder is not { } root) return [];
        var selected = _folderFiles.SelectedItems.OfType<WorkspaceTreeNode>()
                                   .Where(node => node.IsFileSystemItem)
                                   .DistinctBy(node => node.RelativePath, WorkspacePathBoundary.Comparer).ToArray();
        return selected.Where(node => !selected.Any(parent => parent.IsFolder && !ReferenceEquals(parent, node)
            && WorkspacePathBoundary.Contains(Path.Combine(root, parent.RelativePath), Path.Combine(root, node.RelativePath)))).ToArray();
    }

    private void RefreshFolderSelection()
    {
        var count = SelectedFolderItems().Length;
        _folderSelectionCount.Text = count + " selected";
        AutomationProperties.SetName(_folderSelectionCount, count + " selected workspace items");
        RefreshFeatureMenus();
    }

    private MarkdownBatchTarget[] CaptureFolderSelection()
    {
        return _folderFiles.SelectedItems.OfType<WorkspaceTreeNode>().Where(node => node.IsFileSystemItem)
                           .Select(node => new MarkdownBatchTarget(node.RelativePath, node.IsDocument)).ToArray();
    }

    private void RestoreFolderSelection(IReadOnlyList<MarkdownBatchTarget> selected)
    {
        var roots = _folderFiles.ItemsSource?.Cast<WorkspaceTreeNode>().ToArray() ?? [];
        _restoringFolderSelection = true;
        try
        {
            _folderFiles.SelectedItems.Clear();
            foreach (var entry in selected)
            {
                if (FindFolderNode(roots, entry.RelativePath, entry.IsDocument) is not { } node) continue;
                WorkbenchTreeNavigation.ExpandAncestors(roots, node, parent => parent.Children, parent => parent.IsExpanded = true);
                _folderFiles.SelectedItems.Add(node);
            }
        }
        finally
        {
            _restoringFolderSelection = false;
        }
        RefreshFolderSelection();
    }
    private static IEnumerable<WorkspaceTreeNode> EnumerateFolderNodes(IEnumerable<WorkspaceTreeNode> roots)
    {
        foreach (var node in roots)
        {
            yield return node;
            foreach (var child in EnumerateFolderNodes(node.Children)) yield return child;
        }
    }

}
