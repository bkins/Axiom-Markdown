using System.Text.Json;
using Axiom.Core;

namespace Axiom.Infrastructure;

public sealed class EditorPreferencesStore(string stateRoot)
{
    private string PathName => Path.Combine(stateRoot, "editor.json");

    public MarkdownPreferences Load()
    {
        if (!File.Exists(PathName))
        {
            return new();
        }

        var value = JsonSerializer.Deserialize<MarkdownPreferences>(File.ReadAllText(PathName)) ?? throw new IOException("Editor preferences are invalid.");
        if (!Enum.IsDefined(value.Appearance) || !Enum.IsDefined(value.MenuStyle) || !double.IsFinite(value.FontSize) || value.FontSize is < 8 or > 40 || value.TabWidth is < 1 or > 8)
        {
            throw new IOException("Editor preferences are invalid.");
        }

        if (value.ToolbarCommands is null || value.ToolbarCommands.Length > 1000)
        {
            throw new IOException("Toolbar preferences are invalid.");
        }
        try
        {
            ValidateDictionary(value);
        }
        catch (ArgumentException error)
        {
            throw new IOException("Personal dictionary settings are invalid.", error);
        }
        var toolbarIds = value.ToolbarCommands.Length == 0 ? [] : value.ToolbarCommands.Split(',');
        if (toolbarIds.Any(string.IsNullOrWhiteSpace) || toolbarIds.Distinct(StringComparer.Ordinal).Count() != toolbarIds.Length)
        {
            throw new IOException("Toolbar command IDs must be nonempty and unique.");
        }

        return value;
    }

    public void Save(MarkdownPreferences value)
    {
        ValidateDictionary(value);
        Directory.CreateDirectory(stateRoot);
        var temporary = PathName + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(value));
            File.Move(temporary, PathName, true);
        }
        finally
        {
            if (File.Exists(temporary))
            {
                File.Delete(temporary);
            }
        }
    }

    public static void ValidateDictionary(MarkdownPreferences value)
    {
        if (value.PersonalDictionary is null || value.PersonalDictionary.Length > 81000 || value.PersonalWords.Length > 1000
            || value.PersonalWords.Any(word => word.Length is < 1 or > 80 || word.Any(character => !char.IsLetter(character) && character is not ('\'' or '’'))))
        {
            throw new ArgumentException("Personal dictionary allows up to 1,000 words of 1–80 letters or apostrophes.");
        }
    }
}
