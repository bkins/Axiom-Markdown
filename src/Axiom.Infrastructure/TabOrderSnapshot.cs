namespace Axiom.Infrastructure;

public sealed record TabOrderSnapshot
{
    public int FormatVersion { get; init; } = 1;
    public List<TabOrderEntry> Entries { get; init; } = [];
}
