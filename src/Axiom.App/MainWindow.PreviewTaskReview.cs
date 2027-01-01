namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyPreviewTaskForReviewAsync()
    {
        for (var attempt = 0; attempt < 100 && !_ready; attempt++) await Task.Delay(50);
        if (!_ready) throw new IOException("The owned preview did not become ready.");
        var checks = new Dictionary<string, bool>();
        var tab = Current!;
        var original = tab.Editor.Text;
        const string source = "# Tasks\n- [ ] Preview fixture\n";
        tab.Editor.Text = source;
        RenderPreview();
        var token = tab.Token;
        var offset = source.IndexOf("[ ]", StringComparison.Ordinal) + 1;
        foreach (var request in new[]
                 {
                     $"axiom-task://other/{token}/{offset}/0"
                   , $"axiom-task://toggle/{token}/{offset}/2"
                   , $"axiom-task://toggle/{token}/{offset}/0?extra=1"
                   , $"axiom-task://toggle/old/{offset}/0"
                 })
        {
            await FollowLinkAsync(new Uri(request));
        }
        checks["MalformedTaskRequestsDoNotChangeTheBuffer"] = tab.Editor.Text == source;
        var ready = await PreviewConditionForReviewAsync(tab, "document.querySelectorAll('a.task-toggle').length === 1");
        checks["TaskCheckboxRendersInOwnedPreview"] = ready;
        await _preview.InvokeScript("document.querySelector('a.task-toggle').click(); true");
        for (var attempt = 0; attempt < 40 && tab.Editor.Text == source; attempt++) await Task.Delay(50);
        checks["PreviewTaskNavigationChangesOnlyTheWorkingBuffer"] = tab.Editor.Text == source.Replace("[ ]", "[x]", StringComparison.Ordinal);
        tab.Editor.Undo();
        checks["PreviewTaskChangeIsOneUndo"] = tab.Editor.Text == source;
        await FollowLinkAsync(new Uri($"axiom-task://toggle/{token}/{offset}/0"));
        checks["OldTaskTokenCannotReplayAfterUndo"] = tab.Editor.Text == source;
        var keyboardReady = await PreviewConditionForReviewAsync(tab
            , "window.__axiomViewKeys && document.querySelector('a.task-toggle')?.getAttribute('aria-checked') === 'false'");
        if (keyboardReady)
        {
            await _preview.InvokeScript("(() => { const task = document.querySelector('a.task-toggle'); task.focus(); task.dispatchEvent(new KeyboardEvent('keydown', { key: ' ', bubbles: true })); return true; })()");
            for (var attempt = 0; attempt < 40 && tab.Editor.Text == source; attempt++) await Task.Delay(50);
        }
        checks["PreviewSpaceHandlerTogglesTheCurrentTask"] = keyboardReady && tab.Editor.Text == source.Replace("[ ]", "[x]", StringComparison.Ordinal);
        tab.Editor.Text = original;
        return checks;
    }
}
