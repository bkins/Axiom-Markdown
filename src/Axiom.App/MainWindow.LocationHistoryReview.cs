using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyLocationHistoryForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var workspace = Path.Combine(root, "workspace");
        Directory.CreateDirectory(workspace);
        var saved = string.Join("\n\n", Enumerable.Range(1, 120).Select(index => "## Section " + index + "\n\nParagraph " + index + " provides a stable source block for navigation."));
        var firstPath = Path.Combine(workspace, "First.md");
        var secondPath = Path.Combine(workspace, "Second.md");
        var thirdPath = Path.Combine(workspace, "Third.md");
        foreach (var path in new[] { firstPath, secondPath, thirdPath }) await File.WriteAllTextAsync(path, saved);
        await SetFolderAsync(workspace);
        await OpenAsync(firstPath);
        var first = Current!;
        first.Editor.AppendText("\nfirst unsaved source");
        first.Editor.Select(18, 0);
        var firstSource = first.Session.Text;
        var firstDocument = first.Editor.Document;
        await PreviewConditionForReviewAsync(first, "document.querySelectorAll('.source-block').length > 200");
        await WaitForLocationAcknowledgmentForReviewAsync(first);
        var back = (Button)_toolbarControls["navigation.back"];
        var forward = (Button)_toolbarControls["navigation.forward"];
        checks["BackAndForwardStartUnavailableWithVisibleControls"] = back.IsVisible && forward.IsVisible && !back.IsEnabled && !forward.IsEnabled;
        await _preview.InvokeScript("window.scrollTo(0,(document.scrollingElement.scrollHeight-window.innerHeight)*0.55); true");
        await Task.Delay(150);
        var departure = await CaptureNavigationLocationAsync(first);
        await NavigateDestinationAsync("Second.md", first);
        var second = Current!;
        second.Editor.AppendText("\nsecond unsaved source");
        second.Editor.Select(33, 0);
        var secondSource = second.Session.Text;
        await PreviewConditionForReviewAsync(second, "document.querySelectorAll('.source-block').length > 200");
        await WaitForLocationAcknowledgmentForReviewAsync(second);
        checks["SuccessfulLocalLinkRecordsBackWithoutSavingSource"] = ReferenceEquals(Current, second) && !ReferenceEquals(first, second)
            && back.IsEnabled && !forward.IsEnabled && first.Session.IsDirty && first.Session.Text == firstSource;
        back.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await WaitForCurrentOperationAsync();
        var restored = await PreviewConditionForReviewAsync(first, "window.scrollY > 100");
        await WaitForLocationAcknowledgmentForReviewAsync(first);
        var returned = await CaptureNavigationLocationAsync(first);
        checks["ToolbarBackRestoresCaretAndTheIndependentPreviewLocation"] = ReferenceEquals(Current, first) && first.Editor.CaretOffset == 18
            && restored && departure is not null && returned is not null && Math.Abs(departure.PreviewSourceOffset - returned.PreviewSourceOffset) < 120;
        first.Editor.TextArea.RaiseEvent(new KeyEventArgs { RoutedEvent = KeyDownEvent, Key = Key.Right, KeyModifiers = KeyModifiers.Alt });
        await WaitForCurrentOperationAsync();
        checks["AltRightRestoresForwardDocumentCaretAndDirtyBuffer"] = ReferenceEquals(Current, second) && second.Editor.CaretOffset == 33
            && second.Session.Text == secondSource && second.Session.IsDirty && !forward.IsEnabled;
        await PreviewConditionForReviewAsync(second, "document.querySelectorAll('.source-block').length > 200");
        await WaitForLocationAcknowledgmentForReviewAsync(second);
        await NavigateDestinationAsync("Third.md", second);
        var third = Current!;
        await PreviewConditionForReviewAsync(third, "document.querySelectorAll('.source-block').length > 200");
        await WaitForLocationAcknowledgmentForReviewAsync(third);
        File.Delete(secondPath);
        await _sharedCommands.ExecuteAsync("navigation.back");
        checks["MissingIntermediateTargetIsSkippedWithoutClosingItsDirtyTab"] = ReferenceEquals(Current, first) && _items.Contains(second)
            && second.Session.Text == secondSource && second.Session.IsDirty && _status.Text!.Contains("skipped 1", StringComparison.Ordinal);
        await PreviewConditionForReviewAsync(first, "document.querySelectorAll('.source-block').length > 200");
        await WaitForLocationAcknowledgmentForReviewAsync(first);
        await _sharedCommands.ExecuteAsync("navigation.forward");
        checks["SkippedLocationDoesNotBecomeTheForwardDestination"] = ReferenceEquals(Current, third);
        await PreviewConditionForReviewAsync(third, "document.querySelectorAll('.source-block').length > 200");
        await WaitForLocationAcknowledgmentForReviewAsync(third);
        await _sharedCommands.ExecuteAsync("navigation.back");
        await PreviewConditionForReviewAsync(first, "document.querySelectorAll('.source-block').length > 200");
        await WaitForLocationAcknowledgmentForReviewAsync(first);
        await NavigateDestinationAsync("Third.md", first);
        checks["NewLocalNavigationClearsTheForwardBranch"] = ReferenceEquals(Current, third) && !_locationHistory.CanNavigate(true) && !forward.IsEnabled;
        await PreviewConditionForReviewAsync(third, "document.querySelectorAll('.source-block').length > 200");
        await WaitForLocationAcknowledgmentForReviewAsync(third);
        await _preview.InvokeScript("window.scrollTo(0,0); true");
        await Task.Delay(100);
        await NavigateDestinationAsync("#section-90", third);
        var heading = await PreviewConditionForReviewAsync(third, "window.scrollY > 100");
        await _sharedCommands.ExecuteAsync("navigation.back");
        checks["SamePageHeadingNavigationReturnsToItsPreviousPreviewLocation"] = heading && ReferenceEquals(Current, third)
            && await PreviewConditionForReviewAsync(third, "window.scrollY < 25");
        await NavigateDestinationAsync("#missing-heading", third);
        checks["MissingHeadingDoesNotClearTheForwardBranch"] = _locationHistory.CanNavigate(true);
        checks["HistoryReusesDirtyEditorDocumentsAndUndoWithoutSaving"] = ReferenceEquals(firstDocument, first.Editor.Document)
            && first.Session.Text == firstSource && first.Session.IsDirty && first.Editor.CanUndo && second.Editor.CanUndo
            && await File.ReadAllTextAsync(firstPath) == saved && await File.ReadAllTextAsync(thirdPath) == saved && !File.Exists(secondPath);
        var otherFolder = Path.Combine(root, "other-workspace");
        Directory.CreateDirectory(otherFolder);
        await SetFolderAsync(otherFolder);
        checks["ChangingFolderClearsSessionLocationHistory"] = !_locationHistory.CanNavigate(false) && !_locationHistory.CanNavigate(true)
            && ReferenceEquals(Current, third) && first.Session.Text == firstSource;
        return checks;
    }

    private async Task<bool> WaitForLocationAcknowledgmentForReviewAsync(EditorTab tab)
    {
        for (var attempt = 0; attempt < 50; attempt++)
        {
            if (ReferenceEquals(Current, tab) && PreviewAtCaretAvailability().Enabled) return true;
            await Task.Delay(100);
        }
        return false;
    }
}
