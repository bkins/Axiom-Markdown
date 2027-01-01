using System.Text.Json;

namespace Axiom.Infrastructure;

public sealed class KeyboardShortcutStore(string stateRoot)
{
    private string FilePath => Path.Combine(stateRoot, "shortcuts.json");

    public KeyboardShortcutPreferences Load()
    {
        if (!File.Exists(FilePath)) return new();
        if (new FileInfo(FilePath).Length > 65536) throw new IOException("Keyboard shortcut settings are too large.");
        try
        {
            var value = JsonSerializer.Deserialize<KeyboardShortcutPreferences>(File.ReadAllText(FilePath))
                        ?? throw new IOException("Keyboard shortcut settings are empty.");
            Validate(value);
            return value;
        }
        catch (JsonException error)
        {
            throw new IOException("Keyboard shortcut settings are invalid.", error);
        }
    }

    public void Save(KeyboardShortcutPreferences value)
    {
        Validate(value);
        Directory.CreateDirectory(stateRoot);
        var temporary = FilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(value));
            File.Move(temporary, FilePath, true);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    private static void Validate(KeyboardShortcutPreferences value)
    {
        if (value.FormatVersion != 1 || value.Overrides is null || value.Overrides.Count > 512)
        {
            throw new IOException("Keyboard shortcut settings have an unsupported format.");
        }
        if (value.Overrides.Any(entry => string.IsNullOrWhiteSpace(entry.Key) || entry.Key.Length > 160 || entry.Value?.Length > 80))
        {
            throw new IOException("Keyboard shortcut settings contain invalid entries.");
        }
    }
}
