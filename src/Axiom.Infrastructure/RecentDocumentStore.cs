using System.Text.Json;
using Axiom.Core;

namespace Axiom.Infrastructure;

public sealed class RecentDocumentStore(string stateRoot)
{
    private string FilePath => Path.Combine(stateRoot, "recent-documents.json");

    public IReadOnlyList<RecentDocumentEntry> Load()
    {
        if (!File.Exists(FilePath)) return [];
        if (new FileInfo(FilePath).Length > 1048576) throw new IOException("Recent document history is too large.");
        try
        {
            var snapshot = JsonSerializer.Deserialize<RecentDocumentSnapshot>(File.ReadAllText(FilePath)) ?? throw new IOException("Recent document history is empty.");
            if (snapshot.FormatVersion != 1 || snapshot.Entries is null || snapshot.Entries.Count > 100
                || snapshot.Entries.Any(entry => entry is null || string.IsNullOrWhiteSpace(entry.Path) || !Path.IsPathFullyQualified(entry.Path) || entry.Path.Length > 32767)
                || snapshot.Entries.Select(entry => entry.Path).Distinct(WorkspacePathBoundary.Comparer).Count() != snapshot.Entries.Count)
            {
                throw new IOException("Recent document history has invalid entries or an unsupported format.");
            }
            return snapshot.Entries.OrderByDescending(entry => entry.OpenedUtc).ToArray();
        }
        catch (JsonException error)
        {
            throw new IOException("Recent document history is invalid.", error);
        }
    }

    public void Record(string path)
    {
        var fullPath = Path.GetFullPath(path);
        var entries = Load().Where(entry => !WorkspacePathBoundary.Comparer.Equals(entry.Path, fullPath)).ToList();
        entries.Insert(0, new RecentDocumentEntry(fullPath, DateTimeOffset.UtcNow));
        Save(entries.Take(100).ToList());
    }

    public void Remove(string? path)
    {
        Save(path is null ? [] : Load().Where(entry => !WorkspacePathBoundary.Comparer.Equals(entry.Path, path)).ToList());
    }

    private void Save(List<RecentDocumentEntry> entries)
    {
        Directory.CreateDirectory(stateRoot);
        var temporary = FilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(new RecentDocumentSnapshot { Entries = entries }));
            File.Move(temporary, FilePath, true);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }
}
