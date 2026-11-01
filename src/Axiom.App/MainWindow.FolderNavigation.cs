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
                                                                      Title         = "Open Markdown folder"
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
        _contentSearch.Status.Text = "Folder refreshed; run search for current saved Markdown.";
        var files = await _files.ListMarkdownFilesAsync(root);
        if (_folder is null || !SamePath(_folder, root))
        {
            _locationHistory.Clear();
            _pendingLocationPreview = null;
        }
        _folder            = Path.GetFullPath(root);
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

        var previous = _folderFiles.SelectedItem as WorkspaceTreeNode;
        var filter = _folderFilter.Text?.Trim() ?? "";
        var paths = _folderPaths.Where(path => filter.Length == 0 || path.Contains(filter, StringComparison.OrdinalIgnoreCase));
        var directories = _folderDirectories.Where(path => filter.Length == 0
            || Path.GetRelativePath(root, path).Contains(filter, StringComparison.OrdinalIgnoreCase));
        var matches = paths.ToArray();
        var tree = WorkspaceTreeBuilder.Build(root, matches.Select(path => Path.Combine(root, path)), directories);
        if (filter.Length > 0)
        {
            ExpandFilteredTree(tree);
        }

        _folderFiles.ItemsSource = tree;
        FileFilter.UpdateStatus(matches.Length);
        if (previous is not null) _folderFiles.SelectedItem = FindFolderNode(tree, previous.RelativePath, previous.IsDocument);
        RevealActiveFolderDocument();
        RefreshFileActionRow();
    }

    private static void ExpandFilteredTree(IEnumerable<WorkspaceTreeNode> nodes)
    {
        foreach (var node in nodes)
        {
            node.IsExpanded = true;
            ExpandFilteredTree(node.Children);
        }
    }
}
