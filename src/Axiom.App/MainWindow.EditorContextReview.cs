using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using AvaloniaEdit;
using AvaloniaEdit.Editing;
using AvaloniaEdit.Rendering;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyEditorContextForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var workspace = Path.Combine(root, "workspace");
        Directory.CreateDirectory(workspace);
        var path = Path.Combine(workspace, "Context.md");
        const string saved = "# Axiom Context\n\none two three\nfour five six\n";
        await File.WriteAllTextAsync(path, saved);
        await SetFolderAsync(workspace);
        await OpenAsync(path);
        var tab = Current!;
        tab.Editor.AppendText("\nworking edit\n");
        var source = tab.Session.Text;
        var document = tab.Editor.Document;
        tab.Editor.Select(2, 5);
        UpdateLayout();
        tab.Editor.TextArea.TextView.EnsureVisualLines();
        var inside = tab.Editor.TextArea.TextView.GetVisualPosition(new TextViewPosition(1, 5), VisualYPosition.LineMiddle)
            - tab.Editor.TextArea.TextView.ScrollOffset;
        WorkbenchEditorContextSession.ApplyPointerTarget(tab.Editor, inside);
        checks["PointerContextInsideSelectionRetainsTheSelectedText"] = tab.Editor.SelectedText == "Axiom";
        var outside = tab.Editor.TextArea.TextView.GetVisualPosition(new TextViewPosition(3, 5), VisualYPosition.LineMiddle)
            - tab.Editor.TextArea.TextView.ScrollOffset;
        WorkbenchEditorContextSession.ApplyPointerTarget(tab.Editor, outside);
        checks["PointerContextOutsideSelectionUsesItsActualSourcePosition"] = tab.Editor.SelectionLength == 0
            && tab.Editor.CaretOffset == tab.Editor.Document.GetOffset(3, 5);
        tab.Editor.Select(2, 5);
        Activate();
        tab.Editor.TextArea.Focus();
        tab.Editor.RaiseEvent(new KeyEventArgs { RoutedEvent = KeyDownEvent, Key = Key.F10, KeyModifiers = KeyModifiers.Shift });
        checks["KeyboardContextDefersOpeningUntilTheGestureIsReleased"] = ReferenceEquals(_keyboardContextTarget, tab.Editor) && _keyboardContextMenu is null;
        tab.Editor.RaiseEvent(new KeyEventArgs { RoutedEvent = KeyUpEvent, Key = Key.F10, KeyModifiers = KeyModifiers.Shift });
        await Task.Delay(100);
        var menu = _keyboardContextMenu ?? throw new IOException("The owned keyboard context menu did not open.");
        checks["ActualKeyboardMenuUsesTheSevenApplicableGroups"] = menu.IsOpen && menu.Items.OfType<MenuItem>().Select(group => group.Header?.ToString())
            .SequenceEqual(new[] { "History", "Clipboard", "Format", "Paragraph", "Lists", "Insert", "Search" });
        checks["ImmediateClipboardImageActionHasNoDialogEllipsis"] = ContextActionForReview(menu, "editor.pasteImage").Header?.ToString() == "Paste image";
        checks["ClipboardImageAccessibilityNameMatchesItsAction"] = AutomationProperties.GetName(ContextActionForReview(menu, "editor.pasteImage")) == "Paste image";
        checks["ImageFilePickerRetainsItsDialogEllipsis"] = ContextActionForReview(menu, "editor.insertImage").Header?.ToString() == "Image…";
        checks["ImageContextActionsMatchTheActualHostRegistrations"] = new[] { "editor.insertImage", "editor.pasteImage" }.All(id =>
            ContextActionsForReview(menu).Any(item => WorkbenchCommandPresenter.GetCommandId(item) == id) == (_sharedCommands.Find(id) is not null));
        ContextActionForReview(menu, "editor.format.bold").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        await WaitForCurrentOperationAsync();
        menu.Close();
        checks["GroupedFormattingChangesOnlyTheCapturedSelection"] = tab.Session.Text == source.Replace("Axiom", "**Axiom**", StringComparison.Ordinal)
            && ReferenceEquals(tab.Editor.Document, document);
        menu = BuildEditorContextMenu(tab.Editor);
        ContextActionForReview(menu, "editor.undo").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        await WaitForCurrentOperationAsync();
        checks["GroupedUndoRestoresThePriorDirtyBufferInOneStep"] = tab.Session.Text == source && tab.Session.IsDirty;
        var stale = BuildEditorContextMenu(tab.Editor);
        tab.Editor.AppendText("stale source guard");
        var changed = tab.Session.Text;
        ContextActionForReview(stale, "editor.format.bold").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        await Task.Delay(25);
        checks["StaleContextCannotEditAChangedSourceVersion"] = tab.Session.Text == changed;
        tab.Editor.Undo();
        stale = BuildEditorContextMenu(tab.Editor);
        await NewAsync();
        var other = Current!;
        ContextActionForReview(stale, "editor.format.bold").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        await Task.Delay(25);
        checks["ContextCannotRetargetAnActionToAnotherTab"] = ReferenceEquals(Current, other) && other.Session.Text.Length == 0 && tab.Session.Text == source;
        _tabs.SelectedItem = tab;
        Activate();
        tab.Editor.TextArea.Focus();
        await Task.Delay(75);
        UpdateLayout();
        var rectangle = new RectangleSelection(tab.Editor.TextArea, new TextViewPosition(3, 2), new TextViewPosition(4, 5));
        tab.Editor.TextArea.Caret.Position = rectangle.EndPosition;
        tab.Editor.TextArea.Selection = rectangle;
        menu = BuildEditorContextMenu(tab.Editor);
        var closedEvent = false;
        var busyAtClose = false;
        var currentAtClose = false;
        var sameVersionAtClose = false;
        var capturedVersion = tab.Editor.Document.Version;
        menu.Closed += (_, _) =>
        {
            closedEvent = true;
            busyAtClose = _busy;
            currentAtClose = ReferenceEquals(Current, tab);
            sameVersionAtClose = ReferenceEquals(tab.Editor.Document.Version, capturedVersion);
        };
        menu.Open(tab.Editor);
        await Task.Delay(75);
        checks["RectangleMenuStaysOpenUntilItsExplicitDismissal"] = menu.IsOpen;
        tab.Editor.Select(0, 0);
        menu.Close();
        for (var attempt = 0; attempt < 40 && !ReferenceEquals(tab.Editor.TextArea.Selection, rectangle); attempt++)
        {
            await Task.Delay(25);
        }
        await File.WriteAllTextAsync(Path.Combine(root, "rectangle-context.json"), JsonSerializer.Serialize(new
        {
            ClosedEvent = closedEvent
          , BusyAtClose = busyAtClose
          , CurrentAtClose = currentAtClose
          , SameVersionAtClose = sameVersionAtClose
          , ExpectedStart = rectangle.StartPosition.ToString()
          , ExpectedEnd   = rectangle.EndPosition.ToString()
          , ActualType    = tab.Editor.TextArea.Selection.GetType().Name
          , ActualStart   = tab.Editor.TextArea.Selection.StartPosition.ToString()
          , ActualEnd     = tab.Editor.TextArea.Selection.EndPosition.ToString()
          , SameInstance  = ReferenceEquals(tab.Editor.TextArea.Selection, rectangle)
          , Focus         = tab.Editor.IsKeyboardFocusWithin
          , CurrentTarget = ReferenceEquals(Current, tab)
          , SourceRetained = tab.Session.Text == source
        }));
        checks["DismissalRestoresRectangleAndEditorFocusWithoutEditingSource"] = ReferenceEquals(tab.Editor.TextArea.Selection, rectangle)
            && tab.Editor.IsKeyboardFocusWithin && tab.Session.Text == source;
        tab.Editor.Select(2, 5);
        menu = BuildEditorContextMenu(tab.Editor);
        ContextActionForReview(menu, "editor.selectAll").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        await WaitForCurrentOperationAsync();
        checks["AnExecutedSelectAllKeepsItsNewSelection"] = tab.Editor.SelectedText == source;
        checks["ContextWorkflowsRetainSavedBytesDirtySourceDocumentAndUndo"] = tab.Session.Text == source && tab.Session.IsDirty
            && ReferenceEquals(tab.Editor.Document, document) && tab.Editor.CanUndo && await File.ReadAllTextAsync(path) == saved;
        var imagePath = Path.Combine(root, "owned-image.png");
        using (var fixtureBitmap = new RenderTargetBitmap(new PixelSize(2, 2))) fixtureBitmap.Save(imagePath, PngBitmapEncoderOptions.Default);
        var malformedBytes = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+/aXkAAAAASUVORK5CYII=");
        var malformedRejected = false;
        try
        {
            ValidateImageCanBeDecoded(Axiom.Infrastructure.ImageAssetSnapshotService.FromBytes(malformedBytes, "malformed.png"));
        }
        catch (IOException)
        {
            malformedRejected = true;
        }
        checks["MalformedImageIsRejectedBeforeInsertion"] = malformedRejected && tab.Session.Text == source;
        ImagePathForReview = () => Task.FromResult<string?>(imagePath);
        tab.Editor.Select(source.Length, 0);
        menu = BuildEditorContextMenu(tab.Editor);
        ContextActionForReview(menu, "editor.insertImage").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        await WaitForCurrentOperationAsync();
        checks["ImageContextInsertsRecoverableDataWithoutSaving"] = tab.Session.Text.Contains("data:image/png;base64,", StringComparison.Ordinal)
            && await File.ReadAllTextAsync(path) == saved;
        var imageDraft = (await _state.GetRecoverableDraftsAsync()).SingleOrDefault(draft => draft.DraftKey == tab.Session.DraftKey);
        checks["ImageInsertionProtectsDraftWithoutCreatingAssets"] = imageDraft?.Text == tab.Session.Text
            && !Directory.EnumerateDirectories(workspace, "imported-assets-*", SearchOption.AllDirectories).Any();
        tab.Editor.Undo();
        checks["ImageInsertionUndoesInOneStep"] = tab.Session.Text == source;
        ImagePathForReview = () => Task.FromResult<string?>(null);
        tab.Editor.Select(source.Length, 0);
        menu = BuildEditorContextMenu(tab.Editor);
        ContextActionForReview(menu, "editor.insertImage").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        await WaitForCurrentOperationAsync();
        checks["CancelingImageSelectionRetainsWorkingAndSavedText"] = tab.Session.Text == source && await File.ReadAllTextAsync(path) == saved;
        var pendingImage = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        ImagePathForReview = () => pendingImage.Task;
        menu = BuildEditorContextMenu(tab.Editor);
        ContextActionForReview(menu, "editor.insertImage").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        await Task.Delay(50);
        _tabs.SelectedItem = other;
        pendingImage.SetResult(imagePath);
        await WaitForCurrentOperationAsync();
        checks["PendingImageCannotRetargetAnotherTab"] = ReferenceEquals(Current, other) && tab.Session.Text == source && other.Session.Text.Length == 0;
        ClipboardImageFileForReview = () => Task.FromResult<string?>(null);
        ClipboardImageForReview = () => Task.FromResult<Bitmap?>(new Bitmap(imagePath));
        menu = BuildEditorContextMenu(other.Editor);
        ContextActionForReview(menu, "editor.pasteImage").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        await WaitForCurrentOperationAsync();
        checks["ClipboardBitmapInsertsIntoUntitledBuffer"] = other.Session.Text.Contains("data:image/png;base64,", StringComparison.Ordinal)
            && other.Session.Path is null;
        other.Editor.Undo();
        other.Editor.TextArea.Focus();
        OnKeyDown(other.Editor, new KeyEventArgs
        {
            RoutedEvent = KeyDownEvent
          , Key = Key.V
          , KeyModifiers = KeyModifiers.Control
        });
        await WaitForCurrentOperationAsync();
        checks["CtrlVPastesClipboardBitmapAsARecoverableImage"] = other.Session.Text.Contains("data:image/png;base64,", StringComparison.Ordinal)
            && other.Session.Path is null && await File.ReadAllTextAsync(Path.Combine(workspace, "Context.md")) == saved;
        other.Editor.Undo();
        ClipboardImageForReview = null;
        ClipboardImageFileForReview = () => Task.FromResult<string?>(imagePath);
        var originalImageHash = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(imagePath)));
        OnKeyDown(other.Editor, new KeyEventArgs
        {
            RoutedEvent = KeyDownEvent
          , Key = Key.V
          , KeyModifiers = KeyModifiers.Control
        });
        for (var attempt = 0; attempt < 40 && !other.Session.Text.Contains("data:image/png;base64,", StringComparison.Ordinal); attempt++)
        {
            await Task.Delay(25);
        }
        await WaitForCurrentOperationAsync();
        checks["CtrlVPastesExplorerImageFileAsARecoverableSnapshot"] = other.Session.Text.Contains("data:image/png;base64,", StringComparison.Ordinal)
            && other.Session.Path is null && Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(imagePath))) == originalImageHash
            && !Directory.EnumerateDirectories(workspace, "imported-assets-*", SearchOption.AllDirectories).Any();
        ClipboardImageFileForReview = null;
        var firstFolder = Path.Combine(workspace, "first");
        var secondFolder = Path.Combine(workspace, "second");
        Directory.CreateDirectory(firstFolder);
        Directory.CreateDirectory(secondFolder);
        await SaveToAsync(other, Path.Combine(firstFolder, "Image.md"));
        var firstAssets = Directory.GetFiles(firstFolder, "*", SearchOption.AllDirectories).Where(file => file.EndsWith(".png", StringComparison.OrdinalIgnoreCase)).ToArray();
        await SaveToAsync(other, Path.Combine(secondFolder, "Image.md"));
        var secondAssets = Directory.GetFiles(secondFolder, "*", SearchOption.AllDirectories).Where(file => file.EndsWith(".png", StringComparison.OrdinalIgnoreCase)).ToArray();
        var originalSavedText = await File.ReadAllTextAsync(path);
        var firstHash = firstAssets.Length == 1 ? Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(firstAssets[0]))) : "";
        var secondHash = secondAssets.Length == 1 ? Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(secondAssets[0]))) : "";
        checks["UntitledImageSaveAsCopiesOwnedAssetAndRetainsOriginal"] = firstAssets.Length == 1 && secondAssets.Length == 1
            && firstHash == secondHash && originalSavedText == saved;
        ClipboardImageForReview = null;
        _tabs.SelectedItem = tab;
        var imageHash = Convert.ToHexStringLower(SHA256.HashData(await File.ReadAllBytesAsync(imagePath)));
        tab.Editor.AppendText("\n\n[axiom-import-image-" + imageHash + "]: ../unavailable.png\n");
        var changedReference = tab.Session.Text;
        ImagePathForReview = () => Task.FromResult<string?>(imagePath);
        tab.Editor.Select(source.Length, 0);
        menu = BuildEditorContextMenu(tab.Editor);
        ContextActionForReview(menu, "editor.insertImage").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        var refreshDialog = await WaitForLinkDialogForReviewAsync<ChoiceDialog>(window => window.Title == "Refresh existing image data?");
        ClickLinkChoiceForReview(refreshDialog, "Cancel");
        await WaitForCurrentOperationAsync();
        checks["CancelingImageRefreshRetainsAllExistingReferences"] = tab.Session.Text == changedReference;
        menu = BuildEditorContextMenu(tab.Editor);
        ContextActionForReview(menu, "editor.insertImage").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        refreshDialog = await WaitForLinkDialogForReviewAsync<ChoiceDialog>(window => window.Title == "Refresh existing image data?");
        ClickLinkChoiceForReview(refreshDialog, "Refresh image");
        await WaitForCurrentOperationAsync();
        checks["ConfirmedImageRefreshUpdatesTheExistingReference"] = tab.Session.Text.Contains("data:image/png;base64,", StringComparison.Ordinal)
            && !tab.Session.Text.Contains("../unavailable.png", StringComparison.Ordinal);
        tab.Editor.Undo();
        checks["UndoRestoresTheUnrefreshedReference"] = tab.Session.Text == changedReference;
        ImagePathForReview = null;
        ClipboardReviewForReview = () => Task.FromResult<(string?, byte[]?, Axiom.Infrastructure.ImageAssetSnapshot?, Axiom.Infrastructure.ImageAssetSnapshot?, IReadOnlyList<string>)>(("plain", Encoding.UTF8.GetBytes("<p>rich <strong>text</strong></p>"), null, null, Array.Empty<string>()));
        tab.Editor.Select(source.Length, 0);
        var reviewOperation = _sharedCommands.ExecuteAsync("editor.reviewPaste");
        var pasteReview = await WaitForLinkDialogForReviewAsync<WorkbenchClipboardReviewWindow>();
        pasteReview.CancelButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await reviewOperation;
        checks["CancelingClipboardReviewRetainsDraft"] = tab.Session.Text == changedReference;
        reviewOperation = _sharedCommands.ExecuteAsync("editor.reviewPaste");
        pasteReview = await WaitForLinkDialogForReviewAsync<WorkbenchClipboardReviewWindow>();
        pasteReview.Choices.SelectedItem = pasteReview.Choices.Items.OfType<WorkbenchClipboardChoice>().Single(choice => choice.Id == "html");
        pasteReview.InsertButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await reviewOperation;
        checks["ReviewedHtmlPasteInsertsMarkdownAndProtectsDraft"] = tab.Session.Text.Contains("rich **text**", StringComparison.Ordinal)
            && (await _state.GetRecoverableDraftsAsync()).Any(draft => draft.DraftKey == tab.Session.DraftKey && draft.Text == tab.Session.Text);
        tab.Editor.Undo();
        checks["ReviewedPasteUndoesInOneStep"] = tab.Session.Text == changedReference;
        tab.Editor.Undo();
        tab.Editor.Select(source.Length, 0);
        using var reviewBitmap = new RenderTargetBitmap(new PixelSize(3, 3));
        var bitmapSnapshot = SnapshotBitmap(reviewBitmap);
        ClipboardReviewForReview = () => Task.FromResult<(string?, byte[]?, Axiom.Infrastructure.ImageAssetSnapshot?, Axiom.Infrastructure.ImageAssetSnapshot?, IReadOnlyList<string>)>(("plain", null, bitmapSnapshot, null, Array.Empty<string>()));
        reviewOperation = _sharedCommands.ExecuteAsync("editor.reviewPaste");
        pasteReview = await WaitForLinkDialogForReviewAsync<WorkbenchClipboardReviewWindow>();
        pasteReview.Choices.SelectedItem = pasteReview.Choices.Items.OfType<WorkbenchClipboardChoice>().Single(choice => choice.Id == "bitmap");
        pasteReview.InsertButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await reviewOperation;
        checks["ReviewedBitmapInsertsRecoverableImageWithoutSaving"] = tab.Session.Text.Contains(bitmapSnapshot.DataUri, StringComparison.Ordinal)
            && await File.ReadAllTextAsync(path) == saved;
        tab.Editor.Undo();
        checks["ReviewedBitmapUndoesInOneStep"] = tab.Session.Text == source;
        var fileSnapshot = await new Axiom.Infrastructure.ImageAssetSnapshotService(_paths.Root).ReadAsync(imagePath);
        ClipboardReviewForReview = () => Task.FromResult<(string?, byte[]?, Axiom.Infrastructure.ImageAssetSnapshot?, Axiom.Infrastructure.ImageAssetSnapshot?, IReadOnlyList<string>)>(("https://example.org/path", null, null, fileSnapshot, Array.Empty<string>()));
        reviewOperation = _sharedCommands.ExecuteAsync("editor.reviewPaste");
        pasteReview = await WaitForLinkDialogForReviewAsync<WorkbenchClipboardReviewWindow>();
        pasteReview.Choices.SelectedItem = pasteReview.Choices.Items.OfType<WorkbenchClipboardChoice>().Single(choice => choice.Id == "fileImage");
        pasteReview.InsertButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await reviewOperation;
        checks["ReviewedImageFileRetainsOriginalAndInsertsSnapshot"] = tab.Session.Text.Contains(fileSnapshot.DataUri, StringComparison.Ordinal)
            && Convert.ToHexStringLower(SHA256.HashData(await File.ReadAllBytesAsync(imagePath))) == imageHash;
        tab.Editor.Undo();
        reviewOperation = _sharedCommands.ExecuteAsync("editor.reviewPaste");
        pasteReview = await WaitForLinkDialogForReviewAsync<WorkbenchClipboardReviewWindow>();
        pasteReview.Choices.SelectedItem = pasteReview.Choices.Items.OfType<WorkbenchClipboardChoice>().Single(choice => choice.Id == "link");
        pasteReview.InsertButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await reviewOperation;
        checks["ReviewedWebAddressBecomesMarkdownLink"] = tab.Session.Text.Contains("[https://example.org/path](<https://example.org/path>)", StringComparison.Ordinal);
        tab.Editor.Undo();
        ClipboardReviewForReview = () => Task.FromResult<(string?, byte[]?, Axiom.Infrastructure.ImageAssetSnapshot?, Axiom.Infrastructure.ImageAssetSnapshot?, IReadOnlyList<string>)>(("safe text", [255, 254], null, null, new[] { "Bitmap was not offered: invalid image." }));
        reviewOperation = _sharedCommands.ExecuteAsync("editor.reviewPaste");
        pasteReview = await WaitForLinkDialogForReviewAsync<WorkbenchClipboardReviewWindow>();
        pasteReview.Choices.SelectedItem = pasteReview.Choices.Items.OfType<WorkbenchClipboardChoice>().Single(choice => choice.Id == "text");
        checks["InvalidHtmlDoesNotHideValidPlainText"] = pasteReview.Explanation.Text?.Contains("HTML was not offered", StringComparison.Ordinal) == true
            && pasteReview.Explanation.Text.Contains("Bitmap was not offered", StringComparison.Ordinal);
        pasteReview.CancelButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await reviewOperation;
        ClipboardReviewForReview = null;
        await File.WriteAllTextAsync(Path.Combine(root, "invariant-files.json"), JsonSerializer.Serialize(new[]
        {
            new { Path = path, Sha256 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(saved))) }
        }));
        return checks;
    }

    private static IEnumerable<MenuItem> ContextActionsForReview(ContextMenu menu)
    {
        return menu.Items.OfType<MenuItem>().SelectMany(group => group.Items.OfType<MenuItem>());
    }

    private static MenuItem ContextActionForReview(ContextMenu menu, string id)
    {
        return ContextActionsForReview(menu).Single(item => WorkbenchCommandPresenter.GetCommandId(item) == id);
    }
}
