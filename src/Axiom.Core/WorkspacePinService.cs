namespace Axiom.Core;

public sealed class WorkspacePinService(IWorkspacePinStore store)
{
    public Task<IReadOnlyList<WorkspacePin>> GetPinsAsync(string            workspaceRoot
                                                        , CancellationToken cancellationToken = default)
    {
        return store.GetPinsAsync(WorkspaceService.NormalizeRootPath(workspaceRoot), cancellationToken);
    }

    public Task PinAsync(string            workspaceRoot
                       , string            documentPath
                       , CancellationToken cancellationToken = default)
    {
        var root = WorkspaceService.NormalizeRootPath(workspaceRoot);
        var relativePath = WorkspaceService.GetRelativeDocumentPath(root, documentPath);
        return store.AddPinAsync(root, relativePath, DateTimeOffset.UtcNow, cancellationToken);
    }

    public Task UnpinAsync(string            workspaceRoot
                         , string            documentPath
                         , CancellationToken cancellationToken = default)
    {
        var root = WorkspaceService.NormalizeRootPath(workspaceRoot);
        var relativePath = WorkspaceService.GetRelativeDocumentPath(root, documentPath);
        return store.RemovePinAsync(root, relativePath, cancellationToken);
    }
}
