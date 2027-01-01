namespace Axiom.Core;

public interface IWorkspacePinStore
{
    Task<IReadOnlyList<WorkspacePin>> GetPinsAsync(string            workspaceRoot
                                                 , CancellationToken cancellationToken = default);

    Task AddPinAsync(string            workspaceRoot
                   , string            relativePath
                   , DateTimeOffset    pinnedUtc
                   , CancellationToken cancellationToken = default);

    Task RemovePinAsync(string            workspaceRoot
                      , string            relativePath
                      , CancellationToken cancellationToken = default);
}
