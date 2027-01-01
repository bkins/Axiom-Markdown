using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private static readonly IReadOnlyDictionary<string, string?> StandardShortcuts = new Dictionary<string, string?>
    {
        ["view.mode.fullscreen"] = "F11"
      , ["application.palette"]   = "Ctrl+Shift+P"
      , ["document.new"]          = "Ctrl+N"
      , ["document.open"]         = "Ctrl+O"
      , ["document.save"]         = "Ctrl+S"
      , ["document.saveAll"]      = "Ctrl+Shift+S"
      , ["document.close"]        = "Ctrl+W"
      , ["folder.refresh"]        = "F5"
      , ["folder.filter"]         = "Ctrl+Shift+L"
      , ["view.contentSearch"]    = "Ctrl+Shift+F"
      , ["navigation.back"]       = "Alt+Left"
      , ["navigation.forward"]    = "Alt+Right"
      , ["help.home"]             = "F1"
      , ["editor.find"]           = "Ctrl+F"
      , ["editor.format.bold"]    = "Ctrl+B"
      , ["editor.format.italic"]  = "Ctrl+I"
      , ["editor.format.link"]    = "Ctrl+K"
      , ["view.reading"]          = "Ctrl+Shift+R"
      , ["editor.undo"]           = "Ctrl+Z"
      , ["editor.redo"]           = "Ctrl+Y"
      , ["editor.cut"]            = "Ctrl+X"
      , ["editor.copy"]           = "Ctrl+C"
      , ["editor.paste"]          = "Ctrl+V"
      , ["editor.selectAll"]      = "Ctrl+A"
    };
    private static readonly HashSet<string> NativeShortcutIds = new(StringComparer.Ordinal)
    {
        "editor.undo", "editor.redo", "editor.cut", "editor.copy", "editor.paste", "editor.selectAll"
    };
    private static readonly HashSet<string> FixedShortcutIds = new(StringComparer.Ordinal)
    {
        "view.mode.fullscreen", "application.palette", "document.close", "folder.refresh", "folder.filter", "help.home", "editor.find"
      , "editor.format.bold", "editor.format.italic", "editor.format.link", "navigation.back", "navigation.forward"
    };
    private IReadOnlyDictionary<string, string?> _shortcutBindings = StandardShortcuts;
    private KeyboardShortcutPreferences _shortcutPreferences = new();

    private IReadOnlyList<WorkbenchShortcutField> BuildShortcutFields()
    {
        return _sharedCommands.Commands.OrderBy(command => command.Title, StringComparer.OrdinalIgnoreCase)
                              .Select(command => new WorkbenchShortcutField(command.Id
                                                                           , command.Title
                                                                           , StandardShortcuts.GetValueOrDefault(command.Id)
                                                                           , _shortcutBindings.GetValueOrDefault(command.Id)
                                                                           , FixedShortcutIds.Contains(command.Id) || NativeShortcutIds.Contains(command.Id)))
                              .ToArray();
    }

    private void InitializeShortcutBindings()
    {
        try
        {
            var stored = new KeyboardShortcutStore(_paths.Root).Load();
            var resolved = WorkbenchShortcutRules.Resolve(BuildShortcutFields(), stored.Overrides, preserveExistingOverrides: true);
            _shortcutPreferences = stored;
            _shortcutBindings = resolved;
        }
        catch (Exception error)
        {
            _shortcutPreferences = new();
            _shortcutBindings = WorkbenchShortcutRules.Resolve(BuildShortcutFields(), new Dictionary<string, string?>());
            _status.Text = "Default keyboard shortcuts used; saved settings retained: " + error.Message;
        }
        RefreshFeatureMenus();
    }

    private async Task ShowShortcutSettingsAsync()
    {
        var fields = BuildShortcutFields();
        var window = new WorkbenchShortcutWindow(fields)
                     {
                         RequestedThemeVariant = RequestedThemeVariant
                     };
        window.ApplySelection = values =>
        {
            var known = fields.Select(field => field.Id).ToHashSet(StringComparer.Ordinal);
            var overrides = _shortcutPreferences.Overrides.Where(entry => !known.Contains(entry.Key))
                                                        .ToDictionary(entry => entry.Key, entry => entry.Value, StringComparer.Ordinal);
            foreach (var field in fields.Where(field => !field.IsReadOnly))
            {
                var value = values[field.Id];
                if (value is not null) value = WorkbenchShortcutRules.Normalize(value);
                if (value != field.DefaultGesture) overrides[field.Id] = value;
            }
            var staged = new KeyboardShortcutPreferences { Overrides = overrides };
            WorkbenchShortcutRules.Resolve(fields, staged.Overrides);
            return staged;
        };
        var selected = await window.ShowDialog<KeyboardShortcutPreferences?>(this);
        if (selected is null) return;
        var bindings = WorkbenchShortcutRules.Resolve(fields, selected.Overrides);
        new KeyboardShortcutStore(_paths.Root).Save(selected);
        _shortcutPreferences = selected;
        _shortcutBindings = bindings;
        RefreshFeatureMenus();
    }
}
