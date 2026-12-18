using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;
using AvaloniaEdit;
using AvaloniaEdit.Highlighting;
using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private async Task OpenFolderAsync()
    {
        var choices = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
                                                                  {
                                                                      Title         = "Open Markdown workspace"
                                                                    , AllowMultiple = false
                                                                  });
        if (choices.FirstOrDefault()?.TryGetLocalPath() is not { } root)
        {
            return;
        }

        await SetFolderAsync(root);
    }

    internal async Task SetFolderAsync(string root)
    {
        InvalidateContentSearch();
        _contentSearch.Status.Text = "Workspace refreshed; run search for current saved Markdown.";
        var files = await _files.ListMarkdownFilesAsync(root);
        await LoadWorkStreamsAsync(root);
        if (_folder is null || !SamePath(_folder, root))
        {
            _folderFiles.SelectedItems.Clear();
            _folderFiles.ItemsSource = Array.Empty<WorkspaceTreeNode>();
            _locationHistory.Clear();
            _pendingLocationPreview = null;
            _folderHeadingExpansion.Clear();
            _folderOutlineDocuments.Clear();
            _folderOutlineGeneration++;
        }
        _folder            = Path.GetFullPath(root);
        _openWorkspaceButton.IsVisible = false;
        _workspacePins     = await _workspacePinService.GetPinsAsync(_folder, _lifetime.Token);
        _folderDirectories = files.Folders ?? [];
        _folderLabel.Text  = _folder;
        _folderPaths       = files.Files.Select(path => Path.GetRelativePath(_folder, path)).Order(StringComparer.OrdinalIgnoreCase).ToArray();
        FilterFolder();
        _status.Text = $"{_folderPaths.Count} Markdown files; {files.SkippedDirectories.Count} inaccessible/linked folder(s) skipped.";
        RenderPreview();
    }

    private void FilterFolder()
    {
        if (_folder is not { } root)
        {
            return;
        }

        var previous = CaptureFolderSelection();
        foreach (var document in _folderOutlineDocuments.Values) RememberFolderHeadingExpansion(document);
        var expanded = EnumerateFolderNodes(_folderFiles.Items.OfType<WorkspaceTreeNode>()).Where(node => node.IsFileSystemItem && node.IsExpanded)
            .Select(node => node.RelativePath).ToHashSet(WorkspacePathBoundary.Comparer);
        var filter = _folderFilter.Text?.Trim() ?? "";
        var paths = _folderPaths.Where(path => filter.Length == 0 || path.Contains(filter, StringComparison.OrdinalIgnoreCase));
        var directories = _folderDirectories.Where(path => filter.Length == 0
            || Path.GetRelativePath(root, path).Contains(filter, StringComparison.OrdinalIgnoreCase));
        var matches = paths.ToArray();
        var tree = WorkspaceTreeBuilder.Build(root, matches.Select(path => Path.Combine(root, path)), directories).ToList();
        var pinned = _workspacePins.Where(pin => filter.Length == 0 || pin.RelativePath.Contains(filter, StringComparison.OrdinalIgnoreCase))
                                   .Select(pin => new WorkspaceTreeNode(Path.GetFileName(pin.RelativePath)
                                                                      , pin.RelativePath
                                                                      , true
                                                                      , []
                                                                      , pinned: true
                                                                      , pinAlias: true))
                                   .ToArray();
        if (pinned.Length > 0)
        {
            tree.Insert(0, new WorkspaceTreeNode("Pinned"
                                               , string.Empty
                                               , false
                                               , pinned
                                               , group: true));
        }
        InitializeFolderOutlines(tree);
        if (filter.Length > 0)
        {
            ExpandFilteredTree(tree);
        }

        foreach (var node in EnumerateFolderNodes(tree).Where(node => node.IsFileSystemItem && expanded.Contains(node.RelativePath))) node.IsExpanded = true;
        _folderFiles.ItemsSource = tree;
        FileFilter.UpdateStatus(matches.Length);
        RestoreFolderSelection(previous);
        if (_folderFiles.SelectedItems.Count == 0) RevealActiveFolderDocument();
        RefreshFileActionRow();
    }

    private static void ExpandFilteredTree(IEnumerable<WorkspaceTreeNode> nodes)
    {
        foreach (var node in nodes)
        {
            if (!node.IsFolder) continue;
            node.IsExpanded = true;
            ExpandFilteredTree(node.Children);
        }
    }
}
