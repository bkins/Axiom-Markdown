namespace Axiom.Core;

public sealed record WorkspaceSearchResponse(IReadOnlyList<WorkspaceSearchResult> Results
                                           , IReadOnlyList<string>                SkippedPaths);
