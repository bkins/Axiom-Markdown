using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private static bool HasMarkdownBatchAction(WorkbenchBatchAction action, out MarkdownBatchOperation operation)
    {
        return Enum.TryParse(action.Kind, out operation) && MarkdownBatchService.SupportsOperation(operation);
    }

    private IReadOnlyList<WorkbenchCommand> BuildBatchExplorerCommands(IReadOnlyList<WorkspaceTreeNode> selected)
    {
        var root = _folder;
        var targets = selected.Select(node => new MarkdownBatchTarget(node.RelativePath, node.IsDocument)).ToArray();
        var commands = new List<WorkbenchCommand>();
        foreach (var action in WorkbenchFileBatchActions.All)
        {
            if (!HasMarkdownBatchAction(action, out var operation)) continue;
            commands.Add(new WorkbenchCommand(action.CommandId
                                           , action.Kind + " selected items…"
                                           , () => RunAsync(() => RunCapturedBatchAsync(operation, root!, targets))
                                           , () => BatchSelectionAvailability(operation, root, targets)));
        }
        return commands;
    }

    private WorkbenchCommandAvailability BatchSelectionAvailability(MarkdownBatchOperation             operation
                                                                  , string?                            root
                                                                  , IReadOnlyList<MarkdownBatchTarget> targets)
    {
        if (_busy || _closing) return new(false, "Wait for the current operation to finish.");
        if (root is null || targets.Count == 0 || !WorkspacePathBoundary.Comparer.Equals(root, _folder)) return new(false, "Select items in the current workspace first.");
        if (operation == MarkdownBatchOperation.Recycle && !OperatingSystem.IsWindows()) return new(false, "Recycle Bin operations require Windows.");
        try
        {
            foreach (var target in targets)
            {
                var path = _workspaceOperations.Resolve(root, target.RelativePath);
                if (target.IsDocument ? !File.Exists(path) : !Directory.Exists(path)) return new(false, "A captured workspace item no longer exists.");
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return new(false, error.Message);
        }

        if (operation != MarkdownBatchOperation.Open && AffectedBatchDocuments(root, targets).Any(tab => tab.Session.IsDirty || tab.Session.Conflict is not null))
        {
            return new(false, "Save affected documents and resolve their conflicts before this batch.");
        }
        return WorkbenchCommandAvailability.Available;
    }

    private Task RunSelectedFolderItemsAsync(MarkdownBatchOperation operation)
    {
        var root = _folder ?? throw new IOException("Open a workspace folder first.");
        var targets = SelectedFolderItems().Select(node => new MarkdownBatchTarget(node.RelativePath, node.IsDocument)).ToArray();
        return RunCapturedBatchAsync(operation, root, targets);
    }

    private EditorTab[] AffectedBatchDocuments(string root, IReadOnlyList<MarkdownBatchTarget> targets)
    {
        return Documents.Where(tab => tab.Session.Path is { } path && targets.Any(target => target.IsDocument
            ? WorkspacePathBoundary.Comparer.Equals(path, Path.Combine(root, target.RelativePath))
            : WorkspacePathBoundary.Contains(Path.Combine(root, target.RelativePath), path, includeRoot: true))).ToArray();
    }
}
