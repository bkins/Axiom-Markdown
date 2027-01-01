namespace Axiom.App;

public sealed partial class MainWindow
{
    private readonly WorkbenchLocationHistory<DocumentNavigationLocation> _locationHistory = new();
    private (EditorTab Tab, string Source, int Offset)? _pendingLocationPreview;

    private async Task<DocumentNavigationLocation?> CaptureNavigationLocationAsync(EditorTab tab)
    {
        if (tab.Session.Path is not { } path) return null;
        var source = tab.Session.Text;
        var token = tab.Token;
        var caret = tab.Editor.CaretOffset;
        var previewOffset = caret;
        if (PreviewAtCaretAvailability().Enabled)
        {
            try
            {
                var result = await _preview.InvokeScript(WorkbenchPreviewScrollScript.ReadUserScroll(token));
                if (WorkbenchPreviewScrollSnapshot.Parse(result) is { } snapshot) previewOffset = snapshot.SourceOffset;
            }
            catch (Exception)
            {
                // A replaced browser page must not prevent source-location navigation.
            }
        }
        return ReferenceEquals(Current, tab) && tab.Session.Text == source && tab.Token == token
            ? new(path, caret, previewOffset) : null;
    }

    private async Task NavigateLocationHistoryAsync(bool forward)
    {
        if (Current is not { } original) return;
        var previous = await CaptureNavigationLocationAsync(original);
        if (!ReferenceEquals(Current, original)) return;
        var skipped = 0;
        while (_locationHistory.TryTakeNext(forward, out var location))
        {
            try
            {
                if (!File.Exists(location!.Path))
                {
                    skipped++;
                    continue;
                }
                await OpenAsync(location.Path);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                skipped++;
                continue;
            }
            if (Current is not { } target || !SamePath(target.Session.Path, location.Path)) continue;
            var offset = Math.Clamp(location.CaretOffset, 0, target.Editor.Document.TextLength);
            target.Editor.Select(offset, 0);
            target.Editor.CaretOffset = offset;
            target.Editor.ScrollToLine(target.Editor.Document.GetLineByOffset(offset).LineNumber);
            target.Editor.TextArea.Focus();
            _pendingLocationPreview = (target, target.Session.Text, location.PreviewSourceOffset);
            await RestoreLocationPreviewAsync(target);
            _locationHistory.RecordReturn(forward, previous);
            _status.Text = skipped == 0 ? "Returned to a document location; working buffers retained."
                : $"Returned to a document location; skipped {skipped} unavailable history locations.";
            RefreshFeatureMenus();
            return;
        }
        _status.Text = skipped > 0 ? $"Skipped {skipped} unavailable history locations; current document retained." : "No document location in that direction.";
        RefreshFeatureMenus();
    }

    private async Task RestoreLocationPreviewAsync(EditorTab tab)
    {
        if (_pendingLocationPreview is not { } pending || !ReferenceEquals(pending.Tab, tab)) return;
        if (!ReferenceEquals(Current, tab) || pending.Source != tab.Session.Text)
        {
            _pendingLocationPreview = null;
            return;
        }
        if (!PreviewAtCaretAvailability().Enabled) return;
        var token = tab.Token;
        var result = await _preview.InvokeScript(WorkbenchPreviewLocation.ScrollToSource(token, Math.Clamp(pending.Offset, 0, tab.Session.Text.Length)));
        if (_pendingLocationPreview == pending && ReferenceEquals(Current, tab) && tab.Token == token && tab.Session.Text == pending.Source
            && result?.Trim().Trim('"') == "true")
        {
            _pendingLocationPreview = null;
            _previewScrollSynchronization.Reset();
        }
    }
}
