using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyFileActionsForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        UpdateLayout();
        checks["NoWorkspaceHidesFileActionRowAndToggle"] = !_fileActionRow.IsVisible && _fileActionRow.DesiredSize.Height == 0
            && !_fileActionToggle.IsVisible && !_preferences.ShowWorkspaceActions;
        var workspace = Path.Combine(root, "workspace");
        var nested = Path.Combine(workspace, "Nested");
        Directory.CreateDirectory(nested);
        var firstPath = Path.Combine(workspace, "First.md");
        var secondPath = Path.Combine(workspace, "Second.md");
        const string saved = "# First\n\nSaved source\n";
        await File.WriteAllTextAsync(firstPath, saved);
        await File.WriteAllTextAsync(secondPath, "# Second\n");
        await SetFolderAsync(workspace);
        checks["WorkspaceRestoresFileActionToggle"] = _fileActionToggle.IsVisible && !_fileActionRow.IsVisible;
        await OpenAsync(firstPath);
        var tab = Current!;
        tab.Editor.AppendText("\nretained dirty source");
        tab.Editor.Select(3, 4);
        var source = tab.Session.Text;
        var document = tab.Editor.Document;
        var caret = tab.Editor.CaretOffset;
        var selection = tab.Editor.SelectionStart;
        var first = new WorkspaceTreeNode("First.md", "First.md", true, []);
        var second = new WorkspaceTreeNode("Second.md", "Second.md", true, []);
        _folderFiles.SelectedItem = null;
        _fileActionToggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        UpdateLayout();
        checks["ExpandedRootOffersOnlyBackedRootActions"] = _fileActionRow.IsVisible && _fileActionRow.Bounds.Height > 0
            && FileActionIdsForReview().SequenceEqual(OperatingSystem.IsWindows()
                ? new[] { "workspace.createDocument", "workspace.manage.createfolder", "workspace.showFolderInExplorer", "workspace.pasteFile", "workspace.refresh" }
                : new[] { "workspace.createDocument", "workspace.manage.createfolder", "workspace.pasteFile", "workspace.refresh" });
        checks["ToggleChoicePersistsWithoutChangingToolbarPlacement"] = new EditorPreferencesStore(_paths.Root).Load().ShowWorkspaceActions
            && !_preferences.ToolbarOnSide;
        _folderFiles.SelectedItem = first;
        RefreshFileActionRow();
        var captured = _fileActionSource!;
        checks["DocumentRowAndContextMenuUseTheSameContributions"] = FileActionIdsForReview().SequenceEqual(BuildExplorerCommands(first).Select(command => command.Id))
            && FileActionIdsForReview().Contains("workspace.manage.duplicate") && FileActionIdsForReview().Contains("workspace.openItem");
        _folderFiles.SelectedItem = second;
        await captured.ExecuteAsync("workspace.openItem");
        checks["AContributedActionUsesItsCapturedTargetAfterSelectionChanges"] = ReferenceEquals(Current, tab) && SamePath(Current?.Session.Path, firstPath);
        var rename = captured.ExecuteAsync("workspace.manage.rename");
        var entry = await WaitForLinkDialogForReviewAsync<TextEntryDialog>();
        checks["RenameDialogNamesTheCapturedFile"] = entry.GetLogicalDescendants().OfType<TextBox>().Single().Text == "First.md";
        ClickLinkChoiceForReview(entry, "Cancel");
        await rename;
        var duplicate = captured.ExecuteAsync("workspace.manage.duplicate");
        var error = await WaitForLinkDialogForReviewAsync<ChoiceDialog>();
        checks["DirtyDocumentGuardRunsBeforeAnyDuplicateWrite"] = error.GetLogicalDescendants().OfType<TextBlock>()
            .Any(text => text.Text?.Contains("Save affected documents", StringComparison.Ordinal) == true) && !OwnedWindows.OfType<TextEntryDialog>().Any();
        ClickLinkChoiceForReview(error, "OK");
        await duplicate;
        _folderFiles.SelectedItem = new WorkspaceTreeNode("Nested", "Nested", false, []);
        RefreshFileActionRow();
        checks["FolderActionsOmitDocumentOnlyOpenAndDuplicate"] = !FileActionIdsForReview().Contains("workspace.openItem")
            && !FileActionIdsForReview().Contains("workspace.manage.duplicate") && FileActionIdsForReview().Contains("workspace.manage.move");
        var alternate = Path.Combine(root, "alternate");
        Directory.CreateDirectory(alternate);
        await SetFolderAsync(alternate);
        checks["AStaleWorkspaceContributionCannotExecute"] = !await captured.ExecuteAsync("workspace.manage.rename") && !OwnedWindows.Any();
        await SetFolderAsync(workspace);
        _folderFiles.SelectedItem = new WorkspaceTreeNode("Missing.md", "Missing.md", true, []);
        RefreshFileActionRow();
        checks["MissingTargetsAreUnavailableAtExecutionTime"] = !await _fileActionSource!.ExecuteAsync("workspace.openItem");
        await _sharedCommands.ExecuteAsync("view.mode.zen");
        checks["FocusedViewTemporarilyOmitsTheActionRow"] = !_fileActionRow.IsVisible && _preferences.ShowWorkspaceActions;
        await _sharedCommands.ExecuteAsync("view.mode.standard");
        checks["FocusedViewExitRestoresTheExpandedChoice"] = _fileActionRow.IsVisible;
        await _sharedCommands.ExecuteAsync("view.fileActions");
        UpdateLayout();
        checks["CommandCollapseRemovesTheWholeRowAndPersists"] = !_fileActionRow.IsVisible && _fileActionRow.DesiredSize.Height == 0
            && !new EditorPreferencesStore(_paths.Root).Load().ShowWorkspaceActions && _fileActionToggle.IsVisible;
        checks["ActionsAndCancellationRetainSourceCaretSelectionUndoAndSavedBytes"] = ReferenceEquals(Current, tab) && ReferenceEquals(document, tab.Editor.Document)
            && tab.Session.Text == source && tab.Session.IsDirty && tab.Editor.CanUndo && tab.Editor.CaretOffset == caret
            && tab.Editor.SelectionStart == selection && tab.Editor.SelectionLength == 4 && await File.ReadAllTextAsync(firstPath) == saved
            && Directory.GetFiles(workspace, "*.md", SearchOption.AllDirectories).Length == 2;

        var savePath = Path.Combine(workspace, "Save caret and undo.md");
        var savedText = string.Join('\n', Enumerable.Range(1, 80).Select(line => $"Saved line {line}"));
        await File.WriteAllTextAsync(savePath, savedText);
        await OpenAsync(savePath);
        var saveTab = Current!;
        saveTab.Editor.AppendText("\nWorking edit");
        var editedText = saveTab.Session.Text;
        var targetOffset = editedText.IndexOf("Saved line 60", StringComparison.Ordinal) + 5;
        saveTab.Editor.Select(targetOffset, 4);
        var saveDocument = saveTab.Editor.Document;
        var saveCaret = saveTab.Editor.CaretOffset;
        var saveSelectionStart = saveTab.Editor.SelectionStart;
        var saveSelectionLength = saveTab.Editor.SelectionLength;

        await SaveAsync(saveTab, false);

        checks["ExplicitSaveRetainsDocumentCaretSelectionAndUndo"] = ReferenceEquals(saveDocument, saveTab.Editor.Document)
            && saveTab.Editor.CaretOffset == saveCaret && saveTab.Editor.SelectionStart == saveSelectionStart
            && saveTab.Editor.SelectionLength == saveSelectionLength && saveTab.Editor.CanUndo
            && !saveTab.Session.IsDirty && await File.ReadAllTextAsync(savePath) == editedText;
        await Task.Delay(400);
        await WaitForCurrentOperationAsync();
        var atomicSaveRetainedPath = SamePath(saveTab.Session.Path, savePath);
        checks["AtomicSaveDoesNotRetargetTheOpenTabToItsTemporaryBackup"] = atomicSaveRetainedPath;
        if (atomicSaveRetainedPath)
        {
            await SaveAsync(saveTab, false);
            await Task.Delay(400);
            await WaitForCurrentOperationAsync();
        }
        checks["ASecondSaveUsesTheOriginalDocumentWithoutSaveAs"] = atomicSaveRetainedPath
            && SamePath(saveTab.Session.Path, savePath) && !saveTab.Session.IsDirty
            && await File.ReadAllTextAsync(savePath) == editedText;
        saveTab.Editor.Undo();
        checks["UndoAfterSaveRevertsOnlyTheWorkingBuffer"] = saveTab.Session.Text == savedText && saveTab.Session.IsDirty
            && await File.ReadAllTextAsync(savePath) == editedText;

        return checks;
    }

    private string[] FileActionIdsForReview()
    {
        return _fileActionRow.Actions.Children.OfType<Button>().Select(button => WorkbenchCommandPresenter.GetCommandId(button)!).ToArray();
    }
}
