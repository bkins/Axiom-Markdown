using Avalonia.Platform.Storage;
using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private async Task RunCapturedBatchAsync(MarkdownBatchOperation             operation
                                           , string                             root
                                           , IReadOnlyList<MarkdownBatchTarget> targets
                                           , string?                            destinationFolderRelative = null)
    {
        RequireBatchContext(root, targets);
        var navigatorEnabled = _folderFiles.IsEnabled;
        _folderFiles.IsEnabled = false;
        MarkdownBatchResult? result = null;
        MarkdownBatchPlan? plan = null;
        string? outcome = null;
        try
        {
            if (operation != MarkdownBatchOperation.Open) await RequireCurrentBatchDocumentsAsync(root, targets);
            if (operation == MarkdownBatchOperation.Move && destinationFolderRelative is null)
            {
                destinationFolderRelative = await ChooseBatchDestinationAsync(root);
                if (destinationFolderRelative is null)
                {
                    outcome = "Move canceled; no selected items changed.";
                    return;
                }
            }
            plan = await new MarkdownBatchService(_paths.Root).ReviewAsync(root, operation, targets, destinationFolderRelative);
            RequireBatchContext(root, targets);
            if (operation == MarkdownBatchOperation.Open)
            {
                outcome = await OpenBatchDocumentsAsync(plan);
                return;
            }
            await RequireCurrentBatchDocumentsAsync(root, targets);
            if (!await ConfirmBatchMutationAsync(plan))
            {
                outcome = operation + " canceled; no selected items changed.";
                return;
            }
            RequireBatchContext(root, targets);
            await RequireCurrentBatchDocumentsAsync(root, targets);
            result = await ApplyBatchMutationAsync(plan);
            outcome = operation + ": " + result.Completed.Count + " of " + plan.Items.Count + " selected items completed.";
            if (!result.Succeeded) await ShowBatchResultAsync(plan, result);
        }
        finally
        {
            try
            {
                EnsureTabAfterBatch();
                WatchDocuments();
                if (WorkspacePathBoundary.Comparer.Equals(root, _folder))
                {
                    try
                    {
                        await SetFolderAsync(root);
                        RestoreFolderSelection(BatchSelectionAfterOperation(targets, plan, result));
                    }
                    catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                    {
                        outcome = (outcome ?? "Batch stopped.") + " Folder refresh failed; open buffers retained: " + error.Message;
                    }
                }
            }
            finally
            {
                _folderFiles.IsEnabled = navigatorEnabled;
                if (outcome is not null) _status.Text = outcome;
            }
        }
    }

    private async Task<string?> ChooseBatchDestinationAsync(string root)
    {
        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title                  = "Move selected items into a workspace folder"
          , AllowMultiple          = false
          , SuggestedStartLocation = await StorageProvider.TryGetFolderFromPathAsync(root)
        });
        if (folders.FirstOrDefault()?.TryGetLocalPath() is not { } path) return null;
        if (!WorkspacePathBoundary.Contains(root, path, includeRoot: true)) throw new IOException("Choose a destination inside the current workspace.");
        var relative = Path.GetRelativePath(root, path);
        return relative == "." ? "" : relative;
    }

    private Task<bool> ConfirmBatchMutationAsync(MarkdownBatchPlan plan)
    {
        var paths = string.Join("\n", plan.Items.Select(item => item.SourceRelative));
        var detail = plan.Operation == MarkdownBatchOperation.Move
            ? "Destination: " + (plan.DestinationFolderRelative?.Length == 0 ? "workspace root" : plan.DestinationFolderRelative) + ". Relative links remain as written."
            : "Items go to the Windows Recycle Bin. Open clean tabs for those items will close; restore files through Windows.";
        var message = paths + "\n\nFolders include all descendants, including items hidden by the filename filter.\n" + detail
            + "\nIf the batch stops, completed operations stay completed and remaining items are left in place.";
        return ConfirmBatchChoiceAsync(plan.Operation.ToString(), message);
    }

    private async Task<bool> ConfirmBatchChoiceAsync(string action, string message)
    {
        return await ChoiceDialog.ShowAsync(this, action + " selected items?", message, action, "Cancel") == action;
    }

    private async Task<string> OpenBatchDocumentsAsync(MarkdownBatchPlan plan)
    {
        var opened = new List<string>();
        try
        {
            foreach (var path in plan.DocumentsToOpen)
            {
                if (_closing || !WorkspacePathBoundary.Comparer.Equals(plan.Root, _folder)) throw new OperationCanceledException("The workspace changed.");
                await OpenAsync(path);
                opened.Add(path);
            }
            return "Opened or activated " + opened.Count + " selected Markdown documents; working buffers retained.";
        }
        catch (Exception error)
        {
            await ChoiceDialog.ShowAsync(this, "Open batch stopped", "Opened " + opened.Count + " of " + plan.DocumentsToOpen.Count
                + ". Existing tabs were retained; remaining files were not opened.\n" + error.Message, "OK");
            return "Open stopped after " + opened.Count + " documents.";
        }
    }

    private async Task RequireCurrentBatchDocumentsAsync(string root, IReadOnlyList<MarkdownBatchTarget> targets)
    {
        var affected = AffectedBatchDocuments(root, targets);
        RequireCleanExplorerDocuments(affected);
        foreach (var tab in affected)
        {
            var disk = await _files.ReadAsync(tab.Session.Path!);
            if (disk.Text != tab.Session.SavedText || disk.LastWriteUtc != tab.Session.LastKnownWriteUtc)
            {
                throw new IOException("A saved file changed outside Axiom. Resolve that change before the batch; nothing was changed: " + tab.Session.Path);
            }
        }
        RequireCleanExplorerDocuments(affected);
    }

    private void RequireBatchContext(string root, IReadOnlyList<MarkdownBatchTarget> targets)
    {
        if (_closing || targets.Count == 0 || !WorkspacePathBoundary.Comparer.Equals(root, _folder))
        {
            throw new IOException("The captured workspace or selection is unavailable. Nothing was changed.");
        }
    }

    private void EnsureTabAfterBatch()
    {
        if (_items.Count == 0) AddTab(_documents.NewDocument());
        else if (_tabs.SelectedIndex < 0) _tabs.SelectedIndex = 0;
    }
}
