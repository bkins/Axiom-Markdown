using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.Input;
using Avalonia.VisualTree;
using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyMultiSelectionForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var workspace = Path.Combine(root, "workspace");
        foreach (var folder in new[] { "Folder", "Target", "Blocked/Folder", "Partial", "Target2", "RecycleProof" }) Directory.CreateDirectory(Path.Combine(workspace, folder));
        var saved = new Dictionary<string, string>
        {
            ["A.md"] = "# A\n"
          , ["B.md"] = "# B\n"
          , ["C.md"] = "# C\n"
          , ["Folder/Child.md"] = "# Child\n"
          , ["Folder/Closed.md"] = "# Closed\n"
          , ["Blocked/Folder/keep.txt"] = "keep destination"
          , ["Partial/P1.md"] = "# P1\n"
          , ["Partial/P2.md"] = "# P2\n"
        };
        foreach (var entry in saved) await File.WriteAllTextAsync(Path.Combine(workspace, entry.Key), entry.Value);
        await File.WriteAllBytesAsync(Path.Combine(workspace, "Folder", "asset.bin"), [1, 2, 3]);
        await SetFolderAsync(workspace);
        await _sharedCommands.ExecuteAsync("view.fileActions");
        _folderFiles.SelectedItem = FolderNodeForSelectionReview("A.md");
        UpdateLayout();
        FolderContainerForSelectionReview("B.md").RaiseEvent(new KeyEventArgs { RoutedEvent = KeyDownEvent, Key = Key.Space, KeyModifiers = KeyModifiers.Control });
        checks["RoutedControlSpaceTogglesTheFocusedItemIntoTheGroup"] = SelectedFolderItems().Length == 2 && _folderSelectionCount.Text == "2 selected";
        SelectFolderTargetsForReview([new("A.md", true)]);
        FolderContainerForSelectionReview("A.md").RaiseEvent(new KeyEventArgs { RoutedEvent = KeyDownEvent, Key = Key.Down, KeyModifiers = KeyModifiers.Shift });
        var extended = SelectedFolderItems().Length == 2;
        FolderContainerForSelectionReview("B.md").RaiseEvent(new KeyEventArgs { RoutedEvent = KeyDownEvent, Key = Key.Up, KeyModifiers = KeyModifiers.Shift });
        checks["RoutedShiftArrowExtendsAndContractsTheActualTreeRange"] = extended && SelectedFolderItems() is [{ RelativePath: "A.md" }];
        SelectFolderTargetsForReview([new("A.md", true), new("B.md", true)]);
        SelectFolderContextTarget(FolderNodeForSelectionReview("B.md"));
        var menu = BuildExplorerContextMenu(FolderNodeForSelectionReview("B.md"));
        var expectedActions = new[] { "workspace.batch.open", "workspace.batch.move", "workspace.batch.recycle" };
        checks["RowAndContextUseOnlyTheThreeBackedBatchActions"] = FileActionIdsForReview().SequenceEqual(expectedActions)
            && menu.Items.OfType<MenuItem>().Select(item => WorkbenchCommandPresenter.GetCommandId(item)).SequenceEqual(expectedActions)
            && !_sharedCommands.Commands.Any(command => command.Id is "workspace.batch.rename" or "workspace.batch.export");
        checks["ContextOnAMemberRetainsTheGroupAndAccessibleCount"] = SelectedFolderItems().Length == 2 && AutomationProperties.GetName(_folderSelectionCount) == "2 selected workspace items";
        SelectFolderContextTarget(null);
        checks["BlankContextClearsTheGroupInsteadOfReusingItsActions"] = SelectedFolderItems().Length == 0 && !FileActionIdsForReview().Contains("workspace.batch.move");
        SelectFolderTargetsForReview([new("A.md", true), new("B.md", true)]);
        var captured = _fileActionSource!;
        var aPath = Path.Combine(workspace, "A.md");
        await OpenAsync(aPath);
        var a = Current!;
        a.Editor.AppendText("retained dirty A");
        a.Editor.Select(2, 3);
        var aText = a.Session.Text;
        var aDocument = a.Editor.Document;
        var aCaret = a.Editor.CaretOffset;
        checks["CapturedDirtySourceDisablesMoveAndRecycleBeforeAnyDialog"] = !await captured.ExecuteAsync("workspace.batch.move")
            && !await captured.ExecuteAsync("workspace.batch.recycle") && !OwnedWindows.Any() && !File.Exists(Path.Combine(workspace, "Target", "A.md"));
        SelectFolderTargetsForReview([new("C.md", true)]);
        await captured.ExecuteAsync("workspace.batch.open");
        checks["CapturedOpenUsesItsOriginalGroupAndRetainsExistingDirtyTabs"] = Documents.Any(tab => tab.Session.Path == Path.Combine(workspace, "B.md"))
            && Documents.All(tab => tab.Session.Path != Path.Combine(workspace, "C.md")) && ReferenceEquals(aDocument, a.Editor.Document)
            && a.Session.Text == aText && a.Session.IsDirty && a.Editor.CaretOffset == aCaret && a.Editor.SelectionLength == 3;
        var b = Documents.Single(tab => tab.Session.Path == Path.Combine(workspace, "B.md"));
        await OpenAsync(Path.Combine(workspace, "Folder", "Child.md"));
        var child = Current!;
        child.Editor.AppendText("dirty descendant");
        var targets = new[] { new MarkdownBatchTarget("B.md", true), new("Folder", false), new(Path.Combine("Folder", "Child.md"), true) };
        SelectFolderTargetsForReview(targets);
        checks["SelectedFolderIncludesItsDirtyDescendantInMutationAvailability"] = !_fileActionSource!.Find("workspace.batch.move")!.Availability().Enabled
            && !_fileActionSource.Find("workspace.batch.recycle")!.Availability().Enabled;
        child.Editor.Undo();
        child.Editor.Select(3, 4);
        var childDocument = child.Editor.Document;
        var childCaret = child.Editor.CaretOffset;
        FolderNodeForSelectionReview("Folder", false).IsExpanded = true;
        await SetFolderAsync(workspace);
        checks["RefreshRetainsMultipleSelectionExpandedFoldersAndAncestorDeduplication"] = _folderFiles.SelectedItems.Count == 3 && SelectedFolderItems().Length == 2
            && FolderNodeForSelectionReview("Folder", false).IsExpanded && _folderSelectionCount.Text == "2 selected";
        _monitor.WatchMany([]);
        await File.WriteAllTextAsync(Path.Combine(workspace, "B.md"), "external B");
        var staleDisk = RunAsync(() => RunCapturedBatchAsync(MarkdownBatchOperation.Move, workspace, targets, "Target"));
        var dialog = await WaitForLinkDialogForReviewAsync<ChoiceDialog>();
        checks["ExternalSavedChangeAbortsEveryMoveBeforeConfirmation"] = dialog.Title == "Operation not completed"
            && !File.Exists(Path.Combine(workspace, "Target", "B.md")) && Directory.Exists(Path.Combine(workspace, "Folder"));
        ClickLinkChoiceForReview(dialog, "OK");
        await staleDisk;
        _monitor.WatchMany([]);
        await File.WriteAllTextAsync(Path.Combine(workspace, "B.md"), saved["B.md"]);
        b.Session.Reload(await _files.ReadAsync(Path.Combine(workspace, "B.md")));
        WatchDocuments();
        var collision = RunAsync(() => RunCapturedBatchAsync(MarkdownBatchOperation.Move, workspace, targets, "Blocked"));
        dialog = await WaitForLinkDialogForReviewAsync<ChoiceDialog>();
        checks["LaterDestinationCollisionPreventsTheFirstHostMove"] = dialog.Title == "Operation not completed"
            && !File.Exists(Path.Combine(workspace, "Blocked", "B.md")) && File.Exists(Path.Combine(workspace, "B.md"));
        ClickLinkChoiceForReview(dialog, "OK");
        await collision;
        await OpenAsync(b.Session.Path!);
        b.Editor.AppendText("temporary");
        b.Editor.Undo();
        b.Editor.Select(1, 2);
        _viewMode.SelectedIndex = 2;
        var bDocument = b.Editor.Document;
        var bCaret = b.Editor.CaretOffset;
        await OpenAsync(aPath);
        RecentDocuments.Record(Path.Combine(workspace, "Folder", "Closed.md"));
        var cancelMove = RunAsync(() => RunCapturedBatchAsync(MarkdownBatchOperation.Move, workspace, targets, "Target"));
        dialog = await WaitForLinkDialogForReviewAsync<ChoiceDialog>();
        var moveConfirmed = dialog.Title == "Move selected items?";
        ClickLinkChoiceForReview(dialog, "Cancel");
        await cancelMove;
        checks["MoveCancellationLeavesAllSelectedPathsAndBuffersUntouched"] = moveConfirmed && File.Exists(Path.Combine(workspace, "B.md"))
            && Directory.Exists(Path.Combine(workspace, "Folder")) && Directory.GetFileSystemEntries(Path.Combine(workspace, "Target")).Length == 0
            && ReferenceEquals(bDocument, b.Editor.Document) && b.Editor.CanRedo && b.Editor.CaretOffset == bCaret;
        SelectFolderTargetsForReview(targets);
        var cancelRecycle = _fileActionSource!.ExecuteAsync("workspace.batch.recycle");
        dialog = await WaitForLinkDialogForReviewAsync<ChoiceDialog>();
        ClickLinkChoiceForReview(dialog, "Cancel");
        await cancelRecycle;
        checks["RegisteredRecycleCancellationDoesNotCloseTabsOrDeleteFiles"] = Documents.Contains(b) && Documents.Contains(child)
            && File.Exists(Path.Combine(workspace, "B.md")) && File.Exists(Path.Combine(workspace, "Folder", "Child.md"));
        var move = RunAsync(() => RunCapturedBatchAsync(MarkdownBatchOperation.Move, workspace, targets, "Target"));
        dialog = await WaitForLinkDialogForReviewAsync<ChoiceDialog>();
        ClickLinkChoiceForReview(dialog, "Move");
        await AwaitBatchWithoutUnexpectedDialogForReviewAsync(move, root);
        var movedB = Path.Combine(workspace, "Target", "B.md");
        var movedChild = Path.Combine(workspace, "Target", "Folder", "Child.md");
        checks["ConfirmedFileAndFolderMoveCompletesBothTargetsWithOriginalContents"] = b.Session.Path == movedB && child.Session.Path == movedChild
            && !File.Exists(Path.Combine(workspace, "B.md")) && !Directory.Exists(Path.Combine(workspace, "Folder"))
            && await File.ReadAllTextAsync(movedB) == saved["B.md"] && await File.ReadAllTextAsync(movedChild) == saved["Folder/Child.md"];
        checks["MovedBuffersRetainCaretSelectionRedoReadingModeAndDocumentIdentity"] = ReferenceEquals(bDocument, b.Editor.Document)
            && ReferenceEquals(childDocument, child.Editor.Document) && b.Editor.CanRedo && child.Editor.CanRedo && b.Editor.CaretOffset == bCaret
            && child.Editor.CaretOffset == childCaret && b.Editor.SelectionLength == 2 && child.Editor.SelectionLength == 4
            && b.ViewMode == WorkbenchDocumentViewMode.PreviewOnly;
        checks["UnrelatedActiveDirtyBufferIsNeitherSavedNorRetargeted"] = ReferenceEquals(Current, a) && ReferenceEquals(aDocument, a.Editor.Document)
            && a.Session.Text == aText && a.Session.IsDirty && a.Editor.CaretOffset == aCaret && a.Editor.SelectionLength == 3 && await File.ReadAllTextAsync(aPath) == saved["A.md"];
        var recent = RecentDocuments.Load();
        checks["ClosedRecentPathsAndSelectedDescendantsFollowTheFolderMove"] = recent.Any(entry => entry.Path == Path.Combine(workspace, "Target", "Folder", "Closed.md"))
            && recent.All(entry => entry.Path != Path.Combine(workspace, "Folder", "Closed.md")) && SelectedFolderItems().Length == 2;
        await VerifyOwnedBatchRecycleForReviewAsync(root, workspace, a, checks);
        await VerifyPartialBatchResultForReviewAsync(workspace, aPath, checks);
        await WriteBatchInvariantFilesForReviewAsync(root, workspace, saved);
        return checks;
    }

    private WorkspaceTreeNode FolderNodeForSelectionReview(string relative, bool document = true)
    {
        var normalized = relative.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);
        return FindFolderNode(_folderFiles.Items.OfType<WorkspaceTreeNode>(), normalized, document) ?? throw new IOException("Fixture tree node missing: " + relative);
    }

    private TreeViewItem FolderContainerForSelectionReview(string relative)
    {
        UpdateLayout();
        var node = FolderNodeForSelectionReview(relative);
        return _folderFiles.GetVisualDescendants().OfType<TreeViewItem>().Single(item => ReferenceEquals(item.DataContext, node));
    }

    private void SelectFolderTargetsForReview(IReadOnlyList<MarkdownBatchTarget> targets)
    {
        RestoreFolderSelection(targets);
        UpdateLayout();
    }

    private async Task AwaitBatchWithoutUnexpectedDialogForReviewAsync(Task operation, string root)
    {
        while (!operation.IsCompleted)
        {
            await Task.Delay(25);
            var dialog = OwnedWindows.OfType<ChoiceDialog>().FirstOrDefault(window => window.Title?.EndsWith("batch stopped", StringComparison.Ordinal) == true
                || window.Title == "Operation not completed");
            if (dialog is null) continue;
            var message = dialog.Title + "\n" + string.Join("\n", dialog.GetLogicalDescendants().OfType<TextBlock>().Select(text => text.Text));
            await File.WriteAllTextAsync(Path.Combine(root, "unexpected-batch-dialog.txt"), message);
            ClickLinkChoiceForReview(dialog, "OK");
            await operation;
            throw new IOException(message);
        }
        await operation;
    }
}
