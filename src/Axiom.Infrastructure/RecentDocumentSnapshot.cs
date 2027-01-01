namespace Axiom.Infrastructure;

public sealed record RecentDocumentSnapshot
{
    public int FormatVersion { get; init; } = 1;
    public List<RecentDocumentEntry> Entries { get; init; } = [];
}
