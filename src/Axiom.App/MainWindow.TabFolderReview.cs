using System.Text;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyTabFolderMoveForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var workspace = Path.Combine(root, "workspace");
        var outside = Path.Combine(root, "outside");
        Directory.CreateDirectory(Path.Combine(workspace, "Nested"));
        Directory.CreateDirectory(Path.Combine(workspace, "Collision"));
        Directory.CreateDirectory(outside);
        var sourcePath = Path.Combine(outside, "Source.md");
        var destination = Path.Combine(workspace, "Nested", "Source.md");
        const string saved = "# Source\r\n\r\n[relative link](Other.md)\r\n";
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(saved)).ToArray();
        await File.WriteAllBytesAsync(sourcePath, bytes);
        await File.WriteAllTextAsync(Path.Combine(workspace, "Collision", "Source.md"), "keep collision");
        await SetFolderAsync(workspace);
        var unsaved = Current!;
        checks["UnsavedTabsCannotOfferAFileMove"] = unsaved.Session.Path is null && !CanDropSavedTab(unsaved, "Nested");
        await OpenAsync(sourcePath);
        var tab = Current!;
        var context = new TabFolderDragContext(workspace, sourcePath);
        checks["SavedExternalTabCanTargetAnExistingWorkspaceFolder"] = CanDropSavedTab(tab, "Nested");
        checks["CollisionPreflightRefusesWithoutOverwriting"] = !CanDropSavedTab(tab, "Collision")
            && await File.ReadAllTextAsync(Path.Combine(workspace, "Collision", "Source.md")) == "keep collision";
        tab.Editor.AppendText("dirty guard");
        checks["DirtySourceCannotOfferAFileMove"] = tab.Session.IsDirty && !CanDropSavedTab(tab, "Nested");
        var dirtyRefused = false;
        try
        {
            await MoveSavedTabIntoFolderAsync(tab, "Nested", context);
        }
        catch (IOException)
        {
            dirtyRefused = true;
        }
        checks["DirtyRefusalDoesNotSaveMoveOrOpenAConfirmation"] = dirtyRefused && !OwnedWindows.Any() && File.Exists(sourcePath) && !File.Exists(destination)
            && tab.Session.IsDirty && tab.Session.Text.EndsWith("dirty guard", StringComparison.Ordinal);
        tab.Editor.Undo();
        tab.Session.RecordConflict(await _files.ReadAsync(sourcePath));
        checks["ConflictSourceCannotOfferAFileMove"] = !CanDropSavedTab(tab, "Nested");
        tab.Session.Reload(await _files.ReadAsync(sourcePath));
        var staleRefused = false;
        try
        {
            await MoveSavedTabIntoFolderAsync(tab, "Nested", new TabFolderDragContext(outside, sourcePath));
        }
        catch (IOException)
        {
            staleRefused = true;
        }
        checks["StaleWorkspaceContextCannotReachConfirmationOrMove"] = staleRefused && !OwnedWindows.Any() && File.Exists(sourcePath) && !File.Exists(destination);
        tab.Editor.Select(3, 4);
        _viewMode.SelectedIndex = 2;
        var document = tab.Editor.Document;
        var caret = tab.Editor.CaretOffset;
        var selection = tab.Editor.SelectionStart;
        var encoding = tab.Session.ObservedEncoding;
        var draftKey = tab.Session.DraftKey;
        var cancel = RunAsync(() => MoveSavedTabIntoFolderAsync(tab, "Nested", context));
        var dialog = await WaitForLinkDialogForReviewAsync<ChoiceDialog>();
        checks["ConfirmationNamesTheSourceAndDestination"] = dialog.Title == "Move saved tab file?"
            && dialog.GetLogicalDescendants().OfType<TextBlock>().Any(text => text.Text?.Contains(sourcePath, StringComparison.Ordinal) == true
                && text.Text.Contains(destination, StringComparison.Ordinal));
        ClickLinkChoiceForReview(dialog, "Cancel");
        await cancel;
        var afterCancel = await File.ReadAllBytesAsync(sourcePath);
        checks["CancellationLeavesSavedBytesPathAndEditorStateUntouched"] = bytes.SequenceEqual(afterCancel) && !File.Exists(destination)
            && tab.Session.Path == sourcePath && ReferenceEquals(document, tab.Editor.Document) && tab.Editor.CanRedo && tab.Editor.IsEnabled
            && tab.Editor.CaretOffset == caret && tab.Editor.SelectionStart == selection && tab.Editor.SelectionLength == 4;
        var otherPath = Path.Combine(outside, "Other.md");
        await File.WriteAllTextAsync(otherPath, "# Other saved\n");
        await OpenAsync(otherPath);
        var other = Current!;
        other.Editor.AppendText("retained unrelated dirty buffer");
        other.Editor.Select(2, 3);
        var otherText = other.Session.Text;
        var otherDocument = other.Editor.Document;
        var otherCaret = other.Editor.CaretOffset;
        var order = _items.ToArray();
        var move = RunAsync(() => MoveSavedTabIntoFolderAsync(tab, "Nested", context));
        dialog = await WaitForLinkDialogForReviewAsync<ChoiceDialog>();
        ClickLinkChoiceForReview(dialog, "Move");
        await move;
        var movedBytes = File.Exists(destination) ? await File.ReadAllBytesAsync(destination) : [];
        checks["ConfirmedMovePreservesExactBytesAndRemovesOnlyItsSourcePath"] = !File.Exists(sourcePath) && bytes.SequenceEqual(movedBytes)
            && tab.Session.Path == destination && await File.ReadAllTextAsync(Path.Combine(workspace, "Collision", "Source.md")) == "keep collision";
        checks["MovedTabRetainsItsEditorDocumentCaretSelectionRedoAndEncoding"] = ReferenceEquals(document, tab.Editor.Document) && tab.Session.Text == saved
            && !tab.Session.IsDirty && tab.Editor.CanRedo && tab.Editor.CaretOffset == caret && tab.Editor.SelectionStart == selection && tab.Editor.SelectionLength == 4
            && tab.Session.ObservedEncoding == encoding && tab.Session.DraftKey == draftKey && tab.Editor.IsEnabled;
        checks["MoveRetainsPerTabReadingModeAndDoesNotReorderTabs"] = tab.ViewMode == WorkbenchDocumentViewMode.PreviewOnly && _items.SequenceEqual(order);
        checks["UnrelatedActiveDirtyDocumentIsNotSavedOrRetargeted"] = ReferenceEquals(Current, other) && ReferenceEquals(otherDocument, other.Editor.Document)
            && other.Session.IsDirty && other.Session.Text == otherText && other.Editor.CanUndo && other.Editor.CaretOffset == otherCaret
            && other.Editor.SelectionLength == 3 && await File.ReadAllTextAsync(otherPath) == "# Other saved\n";
        var recent = RecentDocuments.Load();
        var remembered = new TabOrderStore(_paths.Root).Load().Entries;
        checks["RecentAndTabOrderMetadataFollowTheMovedPath"] = recent.Any(entry => entry.Path == destination) && recent.All(entry => entry.Path != sourcePath)
            && remembered.Any(entry => entry.DraftKey == draftKey && entry.Path == destination);
        checks["InvalidSourceAndDestinationDoNotBecomeValidAfterTheMove"] = !CanDropSavedTab(tab, "Nested")
            && File.Exists(otherPath) && !Directory.Exists(Path.Combine(workspace, "Missing"));
        return checks;
    }
}
