namespace Axiom.Infrastructure;

public sealed record RecentDocumentEntry(string Path, DateTimeOffset OpenedUtc)
{
    public string Label => System.IO.Path.GetFileName(Path) + " — " + Path;
}
