namespace Axiom.Ui;

public static class WorkbenchShortcutRules
{
    private static readonly HashSet<string> Reserved = new(StringComparer.Ordinal)
    {
        "Ctrl+A", "Ctrl+C", "Ctrl+V", "Ctrl+X", "Ctrl+Z", "Ctrl+Y", "Ctrl+Shift+Z"
      , "Ctrl+F", "Ctrl+H", "Ctrl+B", "Ctrl+I", "Ctrl+K", "Ctrl+W", "Ctrl+Enter"
      , "Ctrl+Tab", "Ctrl+Shift+Tab", "Ctrl+Shift+P", "Alt+F", "Alt+E", "Alt+M"
      , "Alt+T", "Alt+V", "Alt+H", "Alt+Left", "Alt+Right", "Alt+F4", "F5", "F10"
    };

    public static IReadOnlyDictionary<string, string?> Resolve(IReadOnlyList<WorkbenchShortcutField>   fields
                                                             , IReadOnlyDictionary<string, string?> overrides
                                                             , bool                                 preserveExistingOverrides = false)
    {
        var known = fields.ToDictionary(field => field.Id, StringComparer.Ordinal);
        var result = fields.ToDictionary(field => field.Id
                                       , field => field.DefaultGesture is null ? null : Normalize(field.DefaultGesture)
                                       , StringComparer.Ordinal);
        var explicitBindings = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var entry in overrides)
        {
            if (!known.TryGetValue(entry.Key, out var field)) continue;
            if (field.IsReadOnly) throw new ArgumentException(field.Title + " retains its fixed binding.");
            var gesture = string.IsNullOrWhiteSpace(entry.Value) ? null : Normalize(entry.Value);
            if (gesture is not null && Reserved.Contains(gesture))
            {
                throw new ArgumentException(gesture + " is reserved for editing, navigation or menu access.");
            }
            result[entry.Key] = gesture;
            explicitBindings[entry.Key] = gesture;
        }
        foreach (var field in fields.Where(field => preserveExistingOverrides && !field.IsReadOnly && !explicitBindings.ContainsKey(field.Id)))
        {
            if (result[field.Id] is { } gesture && explicitBindings.Values.Contains(gesture))
            {
                result[field.Id] = null;
            }
        }
        var used = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in result.Where(entry => entry.Value is not null))
        {
            if (!used.TryAdd(entry.Value!, entry.Key))
            {
                throw new ArgumentException(entry.Value + " conflicts with " + used[entry.Value!] + ".");
            }
        }
        return result;
    }

    public static string Normalize(string value)
    {
        var parts = value.Split('+', StringSplitOptions.TrimEntries);
        if (parts.Length == 0 || parts.Any(string.IsNullOrWhiteSpace)) throw new ArgumentException("Enter a gesture such as Ctrl+Shift+S.");
        var modifiers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var part in parts[..^1])
        {
            var modifier = part.ToUpperInvariant() switch
            {
                "CTRL"  => "Ctrl"
              , "ALT"   => "Alt"
              , "SHIFT" => "Shift"
              , _       => null
            };
            if (modifier is null || !modifiers.Add(modifier)) throw new ArgumentException("Use Ctrl, Alt and Shift once each, followed by a key.");
        }
        if (modifiers.Contains("Ctrl") && modifiers.Contains("Alt")) throw new ArgumentException("Ctrl+Alt is reserved for AltGr text input.");
        var key = parts[^1].ToUpperInvariant();
        if (modifiers.SetEquals(["Alt"]) && key is "LEFT" or "RIGHT") return key == "LEFT" ? "Alt+Left" : "Alt+Right";
        var function = key.StartsWith('F') && int.TryParse(key[1..], out var number) && number is >= 1 and <= 12;
        if (function) key = "F" + int.Parse(key[1..]);
        if (!function && !(key.Length == 1 && char.IsAsciiLetterOrDigit(key[0]))) throw new ArgumentException("Use a letter, digit or F1–F12 key.");
        if (!function && !modifiers.Contains("Ctrl") && !modifiers.Contains("Alt")) throw new ArgumentException("Text keys require Ctrl or Alt to preserve typing.");
        return string.Join('+', new[] { "Ctrl", "Alt", "Shift" }.Where(modifiers.Contains).Append(key));
    }
}
