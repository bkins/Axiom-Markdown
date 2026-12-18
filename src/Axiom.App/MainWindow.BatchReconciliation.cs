using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private async Task<MarkdownBatchResult> ApplyBatchMutationAsync(MarkdownBatchPlan plan)
    {
        var targets = plan.Items.Select(item => new MarkdownBatchTarget(item.SourceRelative, item.IsDocument)).ToArray();
        var affected = AffectedBatchDocuments(plan.Root, targets);
        foreach (var tab in affected) tab.Editor.IsEnabled = false;
        _monitor.WatchMany([]);
        try
        {
            var completed = 0;
            return await new MarkdownBatchService(_paths.Root).ApplyMutationAsync(plan, async item =>
            {
                await ReconcileBatchItemAsync(plan, item);
                completed++;
                _status.Text = plan.Operation + ": " + completed + " of " + plan.Items.Count + " completed.";
            });
        }
        finally
        {
            foreach (var tab in affected.Where(_liveDocuments.Contains)) tab.Editor.IsEnabled = true;
            WatchDocuments();
        }
    }

    private async Task ReconcileBatchItemAsync(MarkdownBatchPlan plan, MarkdownBatchItem item)
    {
        var targets = new[] { new MarkdownBatchTarget(item.SourceRelative, item.IsDocument) };
        var affected = AffectedBatchDocuments(plan.Root, targets);
        var source = _workspaceOperations.Resolve(plan.Root, item.SourceRelative);
        if (plan.Operation == MarkdownBatchOperation.Move)
        {
            var destination = _workspaceOperations.Resolve(plan.Root, item.DestinationRelative!);
            RemapWorkspacePaths(source, destination);
            var paths = new List<(EditorTab Tab, string NewPath)>();
            foreach (var tab in affected)
            {
                var oldPath = tab.Session.Path!;
                var relative = Path.GetRelativePath(source, oldPath);
                var path = relative == "." ? destination : Path.Combine(destination, relative);
                tab.Session.UpdatePath(path);
                tab.RemoteImages.Clear();
                RefreshHeader(tab);
                paths.Add((tab, path));
            }
            RememberTabOrder();
            foreach (var entry in paths)
            {
                if (entry.Tab.Session.DocumentId is { } identity) await _state.RecordIdentityAsync(identity, entry.NewPath);
            }
            RemapBatchRecentDocuments(source, destination, !item.IsDocument, paths.Select(entry => entry.NewPath).ToArray());
            return;
        }
        if (plan.Operation != MarkdownBatchOperation.Recycle) throw new InvalidOperationException("This operation cannot reconcile a file mutation.");
        foreach (var tab in affected)
        {
            await _state.DeleteDraftAsync(tab.Session.DraftKey);
            _items.Remove(tab);
            ReleaseLiveDocument(tab);
        }
        RememberTabOrder();
    }

    private static IReadOnlyList<MarkdownBatchTarget> BatchSelectionAfterOperation(IReadOnlyList<MarkdownBatchTarget> targets
                                                                                 , MarkdownBatchPlan?                 plan
                                                                                 , MarkdownBatchResult?               result)
    {
        if (plan is null || result is null || result.Completed.Count == 0) return targets;
        var selected = new List<MarkdownBatchTarget>();
        foreach (var target in targets)
        {
            var path = Path.Combine(plan.Root, target.RelativePath);
            var completed = result.Completed.FirstOrDefault(item => WorkspacePathBoundary.Comparer.Equals(Path.GetFullPath(Path.Combine(plan.Root, item.SourceRelative)), Path.GetFullPath(path))
                || !item.IsDocument && WorkspacePathBoundary.Contains(Path.Combine(plan.Root, item.SourceRelative), path));
            if (completed is null) selected.Add(target);
            else if (plan.Operation == MarkdownBatchOperation.Move)
            {
                var suffix = Path.GetRelativePath(Path.Combine(plan.Root, completed.SourceRelative), path);
                selected.Add(new(suffix == "." ? completed.DestinationRelative! : Path.Combine(completed.DestinationRelative!, suffix), target.IsDocument));
            }
        }
        return selected;
    }

    private Task ShowBatchResultAsync(MarkdownBatchPlan plan, MarkdownBatchResult result)
    {
        var finished = result.Completed.Select(item => item.SourceRelative).ToHashSet(WorkspacePathBoundary.Comparer);
        var remaining = plan.Items.Where(item => !finished.Contains(item.SourceRelative)).Select(item => item.SourceRelative);
        var completed = result.Completed.Select(item => item.SourceRelative + " → " + (item.DestinationRelative ?? "Windows Recycle Bin"));
        var message = "Workspace: " + plan.Root + "\nCompleted " + result.Completed.Count + " of " + plan.Items.Count + ":\n" + string.Join("\n", completed)
            + "\n\nRemaining items were not attempted:\n" + string.Join("\n", remaining) + "\n\n" + result.Error;
        return ChoiceDialog.ShowAsync(this, plan.Operation + " batch stopped", message, "OK");
    }

    private void RemapBatchRecentDocuments(string source, string destination, bool directory, IReadOnlyList<string> openedPaths)
    {
        var existing = RecentDocuments.Load();
        var migrated = new HashSet<string>(WorkspacePathBoundary.Comparer);
        foreach (var entry in existing.Where(entry => WorkspacePathBoundary.Comparer.Equals(entry.Path, source)
            || directory && WorkspacePathBoundary.Contains(source, entry.Path)))
        {
            var suffix = Path.GetRelativePath(source, entry.Path);
            var path = suffix == "." ? destination : Path.Combine(destination, suffix);
            RecentDocuments.Remove(entry.Path);
            RecentDocuments.Record(path);
            migrated.Add(path);
        }
        foreach (var path in openedPaths.Where(path => !migrated.Contains(path))) RecentDocuments.Record(path);
    }
}
