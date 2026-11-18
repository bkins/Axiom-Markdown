namespace Axiom.App;

public sealed partial class MainWindow
{
    private WorkbenchPreviewScrollController _previewScrollSynchronization = null!;

    private void InitializePreviewSynchronization()
    {
        _previewScrollSynchronization = new WorkbenchPreviewScrollController(CreatePreviewScrollContext
                                                                          , _preview.InvokeScript
                                                                          , error => _status.Text = "Scroll synchronization unavailable: " + error.Message);
        _previewScrollSynchronization.Start();
        Closed += (_, _) => _previewScrollSynchronization.Dispose();
    }

    private WorkbenchPreviewScrollContext? CreatePreviewScrollContext()
    {
        if (_busy || _closing || _openingExternal || Current?.ViewMode != WorkbenchDocumentViewMode.Split || _focusedView is FocusedViewMode.Zen or FocusedViewMode.Presentation || !PreviewAtCaretAvailability().Enabled || Current is not { } tab) return null;
        return new(tab.Editor, tab.Token, tab.Session.Text, tab);
    }

    private Task TogglePreviewScrollAsync()
    {
        _previewScrollSynchronization.SetEnabled(!_previewScrollSynchronization.Enabled);
        _status.Text = _previewScrollSynchronization.Enabled
            ? "Split editor and preview scrolling synchronized. Reading mode remains independent."
            : "Editor and preview scroll independently.";
        return Task.CompletedTask;
    }
}
