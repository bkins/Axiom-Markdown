namespace Axiom.App;

public sealed partial class MainWindow
{
    private string? _previewLocationToken;

    private WorkbenchCommandAvailability PreviewAtCaretAvailability()
    {
        if (Current is not { } tab) return new(false, "Open a document first.");
        var structure = tab.Structure;
        var available = _ready && _preview.IsVisible && structure is not null && structure.Nodes.Count > 0
            && structure.SourceText == tab.Session.Text && _previewLocationToken == tab.Token;
        return new(available, available ? null : "Show the current document preview and wait for it to render.");
    }

    private async Task PreviewAtCaretAsync()
    {
        if (Current is not { } tab || !_ready || !_preview.IsVisible || tab.Structure?.SourceText != tab.Session.Text || _previewLocationToken != tab.Token) return;
        var source = tab.Session.Text;
        var token = tab.Token;
        var offset = tab.Editor.CaretOffset;
        var result = await _preview.InvokeScript(WorkbenchPreviewLocation.ScrollToSource(token, Math.Clamp(offset, 0, source.Length)));
        if (!ReferenceEquals(Current, tab) || tab.Token != token || tab.Session.Text != source) return;
        var succeeded = result?.Trim().Trim('"') == "true";
        if (!succeeded) _previewLocationToken = null;
        _status.Text = succeeded
            ? "Preview positioned at the editor caret; source selection retained."
            : "Preview is not current yet. Wait for rendering, then try again.";
    }

    private async Task ConfirmPreviewLocationAsync(EditorTab tab, string token)
    {
        var result = await _preview.InvokeScript($"document.documentElement.dataset.linkToken === {System.Text.Json.JsonSerializer.Serialize(token)}");
        if (ReferenceEquals(Current, tab) && tab.Token == token && tab.Structure?.SourceText == tab.Session.Text)
        {
            _previewLocationToken = result?.Trim().Trim('"') == "true" ? token : null;
            if (_previewLocationToken is not null && _previewScrollSynchronization is { Enabled: true } synchronization && _viewMode.SelectedIndex == 0)
            {
                synchronization.EditorScrollPending = true;
            }
            RefreshFeatureMenus();
            await RestoreLocationPreviewAsync(tab);
        }
    }
}
