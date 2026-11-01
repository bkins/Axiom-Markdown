using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyPreviewLocationForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var path = Path.Combine(root, "Preview location.md");
        var saved = string.Join("\n\n", Enumerable.Range(1, 90).Select(index => "## Section " + index + "\n\nParagraph " + index + " retains its original source position."));
        await File.WriteAllTextAsync(path, saved);
        await OpenAsync(path);
        var tab = Current!;
        tab.Editor.AppendText("\n\nunsaved source");
        var source = tab.Session.Text;
        var offset = source.IndexOf("## Section 70\n", StringComparison.Ordinal);
        tab.Editor.Select(offset - 3, 3);
        var caret = tab.Editor.CaretOffset;
        var selection = tab.Editor.SelectionStart;
        var undo = tab.Editor.CanUndo;
        var rendered = await PreviewConditionForReviewAsync(tab, "document.querySelectorAll('.source-block').length > 100");
        for (var attempt = 0; attempt < 30 && !PreviewAtCaretAvailability().Enabled; attempt++) await Task.Delay(100);
        checks["CurrentPreviewAcknowledgesTokenAndEnablesCommand"] = rendered && PreviewAtCaretAvailability().Enabled;
        var toolbar = (Button)_toolbarControls["view.previewAtCaret"];
        checks["PreviewAtCaretHasBackedToolbarContribution"] = toolbar.IsVisible && toolbar.IsEnabled && toolbar.Parent is not null;
        await _preview.InvokeScript("window.scrollTo(0,0); true");
        toolbar.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await WaitForCurrentOperationAsync();
        var position = $"(() => {{ const block = [...document.querySelectorAll('.source-block')].find(candidate => +candidate.dataset.sourceStart === {offset}); return block && Math.abs(block.getBoundingClientRect().top - 12) < 25; }})()";
        checks["ToolbarNavigatesToTheCaretBlock"] = await PreviewConditionForReviewAsync(tab, position);
        checks["CaretSelectionSourceAndUndoRemainAttached"] = tab.Session.Text == source && tab.Session.IsDirty
            && tab.Editor.CaretOffset == caret && tab.Editor.SelectionStart == selection && tab.Editor.SelectionLength == 3 && tab.Editor.CanUndo == undo;
        _viewMode.SelectedIndex = 1;
        var hiddenDisabled = !PreviewAtCaretAvailability().Enabled && !toolbar.IsEnabled;
        _viewMode.SelectedIndex = 0;
        checks["HiddenPreviewDisablesLocationAction"] = hiddenDisabled && PreviewAtCaretAvailability().Enabled;
        await _preview.InvokeScript("window.scrollTo(0,0); document.documentElement.dataset.linkToken = 'foreign'; true");
        await _sharedCommands.ExecuteAsync("view.previewAtCaret");
        checks["ForeignRenderedTokenCannotMovePreview"] = ReviewProbe.DecodeScriptResult(await _preview.InvokeScript("window.scrollY < 1")) == "true"
            && _status.Text!.Contains("not current", StringComparison.Ordinal);
        await _preview.InvokeScript($"document.documentElement.dataset.linkToken = {JsonSerializer.Serialize(tab.Token)}; true");
        await ConfirmPreviewLocationAsync(tab, tab.Token);
        var currentBeforeChange = PreviewAtCaretAvailability().Enabled;
        tab.Editor.AppendText(" pending render");
        _previewTimer.Stop();
        var changed = tab.Session.Text;
        await _sharedCommands.ExecuteAsync("view.previewAtCaret");
        checks["ChangedSourceRejectsStaleRenderedStructure"] = currentBeforeChange && !PreviewAtCaretAvailability().Enabled && tab.Session.Text == changed;
        checks["PreviewNavigationNeverSavesMarkdown"] = await File.ReadAllTextAsync(path) == saved;
        return checks;
    }
}
