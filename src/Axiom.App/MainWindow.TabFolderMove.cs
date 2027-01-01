using Avalonia.Input;
using Axiom.Infrastructure;
using Axiom.Core;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private WorkbenchTabDragSession<EditorTab>? FindTabFolderSession(DragEventArgs eventArgs)
    {
        var session = _tabDragController?.FindSession(eventArgs.DataTransfer.TryGetValue(WorkbenchTabDragController<EditorTab>.Format));
        return session?.Context is TabFolderDragContext { WorkspaceRoot: { } root, SourcePath: { } source }
            && WorkspacePathBoundary.Comparer.Equals(root, _folder) && WorkspacePathBoundary.Comparer.Equals(source, session.Source.Session.Path) ? session : null;
    }

    private bool CanDropSavedTab(EditorTab tab, string folderRelative)
    {
        if (_folder is not { } root || tab.Session.Path is not { } source || !_items.Contains(tab) || tab.Session.IsDirty || tab.Session.Conflict is not null) return false;
        try
        {
            new SavedDocumentMoveService(_paths.Root).ValidateTarget(root, source, Path.Combine(folderRelative, Path.GetFileName(source)));
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return false;
        }
    }

    private async Task MoveSavedTabIntoFolderAsync(EditorTab            tab
                                                 , string               folderRelative
                                                 , TabFolderDragContext context)
    {
        RequireCurrentTabMoveContext(tab, context);
        var root = context.WorkspaceRoot!;
        var source = context.SourcePath!;
        var service = new SavedDocumentMoveService(_paths.Root);
        var plan = await service.ReviewAsync(root, source, Path.Combine(folderRelative, Path.GetFileName(source)));
        var disk = await _files.ReadAsync(source);
        RequireCurrentTabMoveContext(tab, context);
        if (disk.Text != tab.Session.SavedText || disk.LastWriteUtc != tab.Session.LastKnownWriteUtc)
        {
            throw new IOException("The saved file changed outside Axiom. Resolve that change before moving; nothing was moved or saved.");
        }
        var choice = await ChoiceDialog.ShowAsync(this
                                                , "Move saved tab file?"
                                                , $"Move {source}\nto {plan.Destination}?\n\nThe saved file is moved without saving the editor or overwriting another file. Relative links are not rewritten and may need adjustment. The open document and Undo history are retained."
                                                , "Move"
                                                , "Cancel");
        if (choice != "Move") return;
        RequireCurrentTabMoveContext(tab, context);
        tab.Editor.IsEnabled = false;
        _monitor.WatchMany([]);
        var moved = false;
        string? historyWarning = null;
        try
        {
            var destination = await service.ApplyAsync(plan);
            moved = true;
            RemapWorkspacePaths(source, destination);
            tab.Session.UpdatePath(destination);
            tab.RemoteImages.Clear();
            RefreshHeader(tab);
            RememberTabOrder();
            if (tab.Session.DocumentId is { } identity) await _state.RecordIdentityAsync(identity, destination);
            try
            {
                RecentDocuments.Remove(source);
                RecentDocuments.Record(destination);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                historyWarning = " Recent history could not be updated: " + error.Message;
            }
            await SetFolderAsync(root);
            RenderPreview();
            _status.Text = "Moved to " + destination + "; source and Undo retained. Relative links were not rewritten." + historyWarning;
        }
        catch (Exception error) when (moved)
        {
            throw new IOException("The saved file moved to " + plan.Destination + ", but refreshing its state failed. Its open buffer and new path were retained. " + error.Message, error);
        }
        finally
        {
            tab.Editor.IsEnabled = true;
            WatchDocuments();
        }
    }

    private void RequireCurrentTabMoveContext(EditorTab tab, TabFolderDragContext context)
    {
        if (_closing || !_items.Contains(tab) || context.WorkspaceRoot is null || context.SourcePath is null
            || !WorkspacePathBoundary.Comparer.Equals(context.WorkspaceRoot, _folder) || !WorkspacePathBoundary.Comparer.Equals(context.SourcePath, tab.Session.Path))
        {
            throw new IOException("The saved tab or workspace changed. Start the move again; nothing was moved.");
        }
        if (tab.Session.IsDirty || tab.Session.Conflict is not null)
        {
            throw new IOException("Save the target document and resolve its conflict before moving its saved file. Nothing was moved, saved or discarded.");
        }
    }
}
