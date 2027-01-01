using Axiom.Core;

namespace Axiom.Infrastructure;

public sealed class MarkdownBatchService(string stateRoot)
{
    private readonly string                      _stateRoot  = Path.GetFullPath(stateRoot);
    private readonly MarkdownWorkspaceOperations _operations = new();
    private readonly FileDocumentStore           _files      = new();

    public async Task<MarkdownBatchPlan> ReviewAsync(string                            root
                                                   , MarkdownBatchOperation            operation
                                                   , IReadOnlyList<MarkdownBatchTarget> targets
                                                   , string?                           destinationFolderRelative = null
                                                   , CancellationToken                 cancellationToken = default)
    {
        root = Path.GetFullPath(root);
        if (!SupportsOperation(operation)) throw new NotSupportedException("This batch operation has no backing service on this host.");
        if (!Directory.Exists(root)) throw new DirectoryNotFoundException("Open an existing workspace folder first.");
        var selected = NormalizeTargets(root, targets);
        if (operation == MarkdownBatchOperation.Open) return await ReviewOpenAsync(root, selected, cancellationToken);
        SavedDocumentMoveService.RejectVersionControlPath(root);
        MarkdownWorkspaceOperations.ValidateAncestors(Path.GetPathRoot(root)!, root);
        var destinations = new HashSet<string>(WorkspacePathBoundary.Comparer);
        var items = new List<MarkdownBatchItem>();
        foreach (var target in selected)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var source = _operations.Resolve(root, target.RelativePath);
            RequireOutsideState(source, !target.IsDocument);
            string? destinationRelative = null;
            if (operation == MarkdownBatchOperation.Move)
            {
                if (destinationFolderRelative is null) throw new IOException("Choose an existing workspace destination folder.");
                destinationRelative = Path.Combine(destinationFolderRelative, Path.GetFileName(source));
                var destination = _operations.ValidateMove(root, target.RelativePath, destinationRelative);
                RequireOutsideState(destination, false);
                if (!destinations.Add(destination)) throw new IOException("Selected items have the same destination name. Nothing was changed.");
            }
            else if (operation == MarkdownBatchOperation.Recycle) _operations.ValidateRecycle(root, target.RelativePath);
            else throw new NotSupportedException("Choose a backed mutation operation.");
            var hash = await WorkspaceContentFingerprint.ItemAsync(root, source, !target.IsDocument, cancellationToken);
            items.Add(new(target.RelativePath, target.IsDocument, destinationRelative, hash));
        }
        return new(root, operation, items, [], destinationFolderRelative);
    }

    public async Task<MarkdownBatchResult> ApplyMutationAsync(MarkdownBatchPlan                 plan
                                                            , Func<MarkdownBatchItem, Task>    completed
                                                            , CancellationToken                cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(completed);
        if (plan.Operation == MarkdownBatchOperation.Open) throw new ArgumentException("Open plans are applied by the document host.", nameof(plan));
        var finished = new List<MarkdownBatchItem>();
        try
        {
            var reviewed = await ReviewAsync(plan.Root, plan.Operation
                                          , plan.Items.Select(item => new MarkdownBatchTarget(item.SourceRelative, item.IsDocument)).ToArray()
                                          , plan.DestinationFolderRelative, cancellationToken);
            if (reviewed.Items.Count != plan.Items.Count || reviewed.Items.Where((item, index) => item != plan.Items[index]).Any())
            {
                throw new IOException("A selected source or destination changed since review. Nothing was changed.");
            }
            foreach (var item in plan.Items)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var source = _operations.Resolve(plan.Root, item.SourceRelative);
                var currentHash = await WorkspaceContentFingerprint.ItemAsync(plan.Root, source, !item.IsDocument, cancellationToken);
                if (!string.Equals(currentHash, item.ReviewedHash, StringComparison.Ordinal)) throw new IOException("A pending source changed; remaining items were not attempted.");
                if (plan.Operation == MarkdownBatchOperation.Move) _operations.Move(plan.Root, item.SourceRelative, item.DestinationRelative!);
                else if (plan.Operation == MarkdownBatchOperation.Recycle) _operations.Recycle(plan.Root, item.SourceRelative);
                else throw new NotSupportedException("Choose a backed mutation operation.");
                finished.Add(item);
                await completed(item);
            }
            return new(finished, false, null);
        }
        catch (OperationCanceledException error)
        {
            return new(finished, true, error.Message);
        }
        catch (Exception error)
        {
            return new(finished, false, error.Message);
        }
    }

    public static bool SupportsOperation(MarkdownBatchOperation operation)
    {
        return operation switch
        {
            MarkdownBatchOperation.Open or MarkdownBatchOperation.Move => true
          , MarkdownBatchOperation.Recycle => OperatingSystem.IsWindows()
          , _ => false
        };
    }

    private MarkdownBatchTarget[] NormalizeTargets(string root, IReadOnlyList<MarkdownBatchTarget> targets)
    {
        ArgumentNullException.ThrowIfNull(targets);
        if (targets.Count == 0) throw new IOException("Select workspace files or folders first.");
        var normalized = targets.Select(target =>
        {
            var path = _operations.Resolve(root, target.RelativePath);
            if (target.IsDocument ? !File.Exists(path) : !Directory.Exists(path)) throw new IOException("A selected item is missing or its type changed: " + target.RelativePath);
            return new MarkdownBatchTarget(Path.GetRelativePath(root, path), target.IsDocument);
        }).DistinctBy(target => target.RelativePath, WorkspacePathBoundary.Comparer).ToArray();
        return normalized.Where(target => !normalized.Any(parent => !parent.IsDocument && parent != target
            && WorkspacePathBoundary.Contains(Path.Combine(root, parent.RelativePath), Path.Combine(root, target.RelativePath)))).ToArray();
    }

    private async Task<MarkdownBatchPlan> ReviewOpenAsync(string                             root
                                                        , IReadOnlyList<MarkdownBatchTarget> targets
                                                        , CancellationToken                  cancellationToken)
    {
        var documents = new List<string>();
        foreach (var target in targets)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var source = _operations.Resolve(root, target.RelativePath);
            if (target.IsDocument)
            {
                MarkdownWorkspaceOperations.RequireMarkdown(source);
                documents.Add(source);
            }
            else
            {
                var discovered = await _files.ListMarkdownFilesAsync(source, cancellationToken);
                if (discovered.SkippedDirectories.Count != 0) throw new IOException("A selected folder scan is incomplete. No documents were opened.");
                documents.AddRange(discovered.Files);
            }
        }
        var paths = documents.Distinct(WorkspacePathBoundary.Comparer).Order(WorkspacePathBoundary.Comparer).ToArray();
        foreach (var path in paths)
        {
            _operations.Resolve(root, Path.GetRelativePath(root, path));
            await _files.ReadAsync(path, cancellationToken);
        }
        var items = targets.Select(target => new MarkdownBatchItem(target.RelativePath, target.IsDocument, null, null)).ToArray();
        return new(root, MarkdownBatchOperation.Open, items, paths, null);
    }

    private void RequireOutsideState(string path, bool directory)
    {
        if (WorkspacePathBoundary.Contains(_stateRoot, path, includeRoot: true)
            || directory && WorkspacePathBoundary.Contains(path, _stateRoot, includeRoot: true))
        {
            throw new IOException("Application state or a folder containing it cannot participate in this batch.");
        }
    }
}
