using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyScrollSynchronizationForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var path = Path.Combine(root, "Synchronized scrolling.md");
        var saved = string.Join("\n\n", Enumerable.Range(1, 150).Select(index => "## Section " + index + "\n\nParagraph " + index + " keeps the editor and preview attached to the same source block."));
        await File.WriteAllTextAsync(path, saved);
        await OpenAsync(path);
        var tab = Current!;
        tab.Editor.AppendText("\n\nretained unsaved source");
        tab.Editor.Select(3, 4);
        var source = tab.Session.Text;
        var document = tab.Editor.Document;
        var caret = tab.Editor.CaretOffset;
        var selection = tab.Editor.SelectionStart;
        var undo = tab.Editor.CanUndo;
        await PreviewConditionForReviewAsync(tab, "document.querySelectorAll('.source-block').length > 200");
        for (var attempt = 0; attempt < 40 && CreatePreviewScrollContext() is null; attempt++)
        {
            await Task.Delay(50);
        }
        RefreshFeatureMenus();
        var toggle = (Button)_toolbarControls["view.scrollSync"];
        checks["SynchronizationStartsOffWithBackedToolbarToggle"] = !_previewScrollSynchronization.Enabled && toggle.IsVisible
            && toggle.Parent is not null && toggle.Opacity == 0.7 && toggle is Avalonia.Controls.Primitives.ToggleButton { IsChecked: false };
        toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await WaitForCurrentOperationAsync();
        checks["ToolbarToggleEnablesSessionSynchronization"] = _previewScrollSynchronization.Enabled && toggle.Opacity == 1
            && toggle is Avalonia.Controls.Primitives.ToggleButton { IsChecked: true };
        await Task.Delay(650);
        tab.Editor.ScrollToLine(180);
        tab.Editor.UpdateLayout();
        tab.Editor.TextArea.TextView.EnsureVisualLines();
        var line = tab.Editor.TextArea.TextView.GetDocumentLineByVisualTop(tab.Editor.TextArea.TextView.VerticalOffset).LineNumber;
        var offset = tab.Editor.Document.GetLineByNumber(line).Offset;
        var condition = $"(() => {{ let block; for (const candidate of document.querySelectorAll('.source-block')) {{ if (+candidate.dataset.sourceStart <= {offset}) block = candidate; else break; }} return block && block.getBoundingClientRect().top < 25 && block.getBoundingClientRect().bottom > 0 && window.scrollY > 100; }})()";
        checks["EditorViewportEventsDriveTheMatchingPreviewBlock"] = await PreviewConditionForReviewAsync(tab, condition);
        await PreviewConditionForReviewAsync(tab, "!!window.__axiomReading");
        var forwardOffset = tab.Editor.TextArea.TextView.VerticalOffset;
        await _preview.InvokeScript("window.dispatchEvent(new WheelEvent('wheel')); window.scrollTo(0,(document.scrollingElement.scrollHeight-window.innerHeight)*0.8); true");
        var reverse = await WaitForEditorScrollForReviewAsync(tab, forwardOffset + 100);
        checks["PreviewUserScrollEventsDriveTheCurrentEditorViewport"] = reverse;
        var editorOffset = tab.Editor.TextArea.TextView.VerticalOffset;
        var previewOffset = ReviewProbe.DecodeScriptResult(await _preview.InvokeScript("window.scrollY"));
        await Task.Delay(800);
        checks["NoObservedScrollFeedbackLoop"] = Math.Abs(tab.Editor.TextArea.TextView.VerticalOffset - editorOffset) < 2
            && ReviewProbe.DecodeScriptResult(await _preview.InvokeScript("window.scrollY")) == previewOffset;
        await _sharedCommands.ExecuteAsync("view.scrollSync");
        tab.Editor.ScrollToLine(20);
        await _preview.InvokeScript("window.dispatchEvent(new WheelEvent('wheel')); window.scrollTo(0,0); true");
        await Task.Delay(500);
        checks["DisabledSynchronizationLeavesPreviewIndependent"] = !_previewScrollSynchronization.Enabled && toggle.Opacity == 0.7
            && toggle is Avalonia.Controls.Primitives.ToggleButton { IsChecked: false }
            && ReviewProbe.DecodeScriptResult(await _preview.InvokeScript("window.scrollY < 1")) == "true";
        await _sharedCommands.ExecuteAsync("view.scrollSync");
        await Task.Delay(500);
        _viewMode.SelectedIndex = 2;
        await Task.Delay(150);
        var readingOffset = tab.Editor.TextArea.TextView.VerticalOffset;
        await _preview.InvokeScript("window.dispatchEvent(new WheelEvent('wheel')); window.scrollTo(0,(document.scrollingElement.scrollHeight-window.innerHeight)*0.6); true");
        await Task.Delay(500);
        checks["ReadingModePausesEditorSynchronization"] = CreatePreviewScrollContext() is null && Math.Abs(tab.Editor.TextArea.TextView.VerticalOffset - readingOffset) < 2;
        _viewMode.SelectedIndex = 0;
        checks["ScrollSynchronizationRetainsCaretSelectionAndDirtySource"] = tab.Editor.CaretOffset == caret && tab.Editor.SelectionStart == selection
            && tab.Editor.SelectionLength == 4 && tab.Session.Text == source && tab.Session.IsDirty && tab.Editor.CanUndo == undo;
        tab.Editor.AppendText("\nrapid refresh one");
        await Task.Delay(300);
        tab.Editor.AppendText("\nrapid refresh two");
        var changed = tab.Session.Text;
        var current = await PreviewConditionForReviewAsync(tab, "document.body.textContent.includes('rapid refresh two')");
        var acknowledged = await WaitForScrollContextForReviewAsync(tab);
        checks["RapidSourceUpdatesUseTheCurrentRenderedGeneration"] = current && acknowledged && _previewLocationToken == tab.Token && tab.Structure?.SourceText == changed;
        var secondPath = Path.Combine(root, "Second synchronized document.md");
        await File.WriteAllTextAsync(secondPath, saved);
        await OpenAsync(secondPath);
        var second = Current!;
        await PreviewConditionForReviewAsync(second, "document.querySelectorAll('.source-block').length > 200");
        await WaitForScrollContextForReviewAsync(second);
        checks["TabSwitchSelectsOnlyItsCurrentScrollContext"] = CreatePreviewScrollContext()?.DocumentIdentity == second && !ReferenceEquals(second, tab)
            && tab.Session.Text == changed && second.Session.Text == saved;
        _tabs.SelectedItem = tab;
        await PreviewConditionForReviewAsync(tab, "document.body.textContent.includes('rapid refresh two')");
        checks["ReturningTabRetainsItsEditorAndDirtySource"] = ReferenceEquals(Current, tab) && tab.Session.Text == changed && tab.Session.IsDirty;
        checks["ScrollAndRefreshDoNotReplaceUndoOrSavedMarkdown"] = ReferenceEquals(document, tab.Editor.Document) && tab.Session.Text == changed && tab.Editor.CanUndo == undo
            && await File.ReadAllTextAsync(path) == saved;
        return checks;
    }

    private static async Task<bool> WaitForEditorScrollForReviewAsync(EditorTab tab, double minimumOffset)
    {
        for (var attempt = 0; attempt < 50; attempt++)
        {
            if (tab.Editor.TextArea.TextView.VerticalOffset > minimumOffset) return true;
            await Task.Delay(100);
        }
        return false;
    }

    private async Task<bool> WaitForScrollContextForReviewAsync(EditorTab tab)
    {
        for (var attempt = 0; attempt < 50; attempt++)
        {
            if (CreatePreviewScrollContext() is { } context && ReferenceEquals(context.DocumentIdentity, tab) && context.Token == tab.Token) return true;
            await Task.Delay(100);
        }
        return false;
    }
}
