using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private RecentDocumentStore RecentDocuments => new(_paths.Root);

    private void RememberRecentDocument(string path)
    {
        try
        {
            RecentDocuments.Record(path);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _status.Text = "Document opened or saved; recent history was not updated: " + error.Message;
        }
    }

    private async Task ShowRecentDocumentsAsync()
    {
        WorkbenchRecentWindow<RecentDocumentEntry>? dialog = null;
        dialog = new WorkbenchRecentWindow<RecentDocumentEntry>(LoadRecentItems(), key =>
        {
            RecentDocuments.Remove(key);
            return Task.FromResult(LoadRecentItems());
        }, () => _ = ShowHelpAsync("Recent documents", dialog));
        if (await dialog.ShowDialog<RecentDocumentEntry?>(this) is not { } selected) return;
        if (!File.Exists(selected.Path))
        {
            _status.Text = "Recent document is unavailable: " + selected.Path + ". History was retained; remove it when ready.";
            return;
        }
        await OpenAsync(selected.Path);
    }

    private IReadOnlyList<WorkbenchRecentItem<RecentDocumentEntry>> LoadRecentItems()
    {
        return RecentDocuments.Load().Select(entry => new WorkbenchRecentItem<RecentDocumentEntry>(entry.Path, entry.Label, entry)).ToArray();
    }
}
