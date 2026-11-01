using System.Text.Json;

namespace Axiom.Infrastructure;

public sealed class TabOrderStore(string stateRoot)
{
    private string FilePath => Path.Combine(stateRoot, "tab-order.json");

    public TabOrderSnapshot Load()
    {
        if (!File.Exists(FilePath)) return new();
        if (new FileInfo(FilePath).Length > 1048576) throw new IOException("Saved tab order is too large.");
        try
        {
            var snapshot = JsonSerializer.Deserialize<TabOrderSnapshot>(File.ReadAllText(FilePath)) ?? throw new IOException("Saved tab order is empty.");
            Validate(snapshot);
            return snapshot;
        }
        catch (JsonException error)
        {
            throw new IOException("Saved tab order is invalid.", error);
        }
    }

    public void Save(TabOrderSnapshot snapshot)
    {
        Validate(snapshot);
        Directory.CreateDirectory(stateRoot);
        var temporary = FilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(snapshot));
            File.Move(temporary, FilePath, true);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    private static void Validate(TabOrderSnapshot snapshot)
    {
        if (snapshot.FormatVersion != 1 || snapshot.Entries is null || snapshot.Entries.Count > 1024)
        {
            throw new IOException("Saved tab order has an unsupported format.");
        }
        if (snapshot.Entries.Any(entry => entry is null || string.IsNullOrWhiteSpace(entry.DraftKey) || entry.DraftKey.Length > 160
                                          || entry.Path is { } path && (!Path.IsPathRooted(path) || path.Length > 32767))
            || snapshot.Entries.Select(entry => entry.DraftKey).Distinct(StringComparer.Ordinal).Count() != snapshot.Entries.Count)
        {
            throw new IOException("Saved tab order contains invalid or duplicate entries.");
        }
    }
}
