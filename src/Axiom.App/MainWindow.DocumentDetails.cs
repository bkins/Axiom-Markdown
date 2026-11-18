using Axiom.Ui;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private async Task ShowDocumentDetailsAsync()
    {
        if (Current is not { } tab)
        {
            return;
        }

        var session = tab.Session;
        var state = session.Conflict is not null
            ? "External conflict; local changes remain in this buffer."
            : session.IsDirty
                ? "Unsaved changes are present in this buffer."
                : "Buffer matches the saved document.";
        var details = string.Join(Environment.NewLine,
        [
            "Path: " + (session.Path ?? "Unsaved document (no file path yet)"),
            "State: " + state,
            "Encoding: " + session.ObservedEncoding,
            "Document identity: " + (session.DocumentId?.ToString() ?? "No document ID"),
            "Recovery: " + _recoveryStatus.Text,
            "Application version: " + _buildIdentity.Text,
            "Local data: " + _paths.Root
        ]);
        var dialog = new WorkbenchDocumentDetailsWindow("Document details", details)
                     {
                         RequestedThemeVariant = RequestedThemeVariant
                     };
        await dialog.ShowDialog(this);
    }

    private Task ShowDiagnosticsAsync()
    {
        var details = MarkdownDiagnosticsProvider.Create(_paths, typeof(MainWindow).Assembly, AppContext.BaseDirectory);
        var dialog = new WorkbenchDocumentDetailsWindow("Axiom Markdown diagnostics", details)
                     {
                         RequestedThemeVariant = RequestedThemeVariant
                     };
        return dialog.ShowDialog(this);
    }
}
