using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media.Imaging;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyShortcutsForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var tab = Current!;
        var saved = tab.Session.Text;
        tab.Editor.AppendText("\nunsaved draft retained\n");
        var dirty = tab.Session.Text;
        await WaitForCurrentOperationAsync();
        var operation = _sharedCommands.ExecuteAsync("application.shortcuts");
        var dialog = OwnedWindows.OfType<WorkbenchShortcutWindow>().Single();
        dialog.Entries["document.new"].Text = "Ctrl+O";
        ClickShortcutButton(dialog, "Apply");
        checks["ShortcutConflictRetainsDialog"] = OwnedWindows.Contains(dialog) && dialog.Validation.Text?.Contains("conflicts", StringComparison.Ordinal) == true;
        checks["EditingAndMenuBindingsRemainReadOnly"] = dialog.Entries["editor.undo"].IsReadOnly && dialog.Entries["application.palette"].IsReadOnly;
        dialog.UpdateLayout();
        using (var bitmap = new RenderTargetBitmap(new PixelSize((int)dialog.ClientSize.Width, (int)dialog.ClientSize.Height), new Vector(96, 96)))
        {
            bitmap.Render(dialog);
            bitmap.Save(Path.Combine(root, "shortcut-conflict.png"), PngBitmapEncoderOptions.Default);
        }
        dialog.Entries["document.new"].Text = "Ctrl+J";
        ClickShortcutButton(dialog, "Apply");
        await operation;
        var stored = new KeyboardShortcutStore(_paths.Root).Load();
        checks["ShortcutApplyPersistsAndReloads"] = stored.Overrides.GetValueOrDefault("document.new") == "Ctrl+J";
        InitializeShortcutBindings();
        checks["ShortcutApplyPersistsAndReloads"] &= _shortcutBindings["document.new"] == "Ctrl+J";
        var fileMenu = _commandGroups.Single(group => Equals(group.Header, "_File"));
        var newCommand = fileMenu.Items.OfType<MenuItem>().Single(item => Equals(item.Tag, "document.new"));
        checks["MenusAndToolbarShowEffectiveBinding"] = newCommand.InputGesture?.Matches(new KeyEventArgs { Key = Key.J, KeyModifiers = KeyModifiers.Control }) == true
                                                        && ToolTip.GetTip(_toolbarControls["document.new"])?.ToString()?.Contains("Ctrl+J", StringComparison.Ordinal) == true;
        var paletteOperation = _sharedCommands.ExecuteAsync("application.palette");
        var palette = OwnedWindows.OfType<WorkbenchCommandPaletteWindow>().Single();
        palette.Search.Text = "document.new";
        await Task.Delay(50);
        var entry = (WorkbenchCommandPaletteEntry)palette.Results.SelectedItem!;
        checks["PaletteShowsEffectiveBindingWithoutOldDefault"] = entry.Display.Contains("Ctrl+J", StringComparison.Ordinal)
                                                                   && !entry.Display.Contains("Ctrl+N", StringComparison.Ordinal);
        palette.CancelButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await paletteOperation;
        operation = _sharedCommands.ExecuteAsync("application.shortcuts");
        dialog = OwnedWindows.OfType<WorkbenchShortcutWindow>().Single();
        ClickShortcutButton(dialog, "Reset defaults");
        ClickShortcutButton(dialog, "Cancel");
        await operation;
        checks["ShortcutResetCancelRetainsAppliedBinding"] = _shortcutBindings["document.new"] == "Ctrl+J"
                                                              && new KeyboardShortcutStore(_paths.Root).Load().Overrides["document.new"] == "Ctrl+J";
        var count = _items.Count;
        tab.Editor.RaiseEvent(new KeyEventArgs
                              {
                                  RoutedEvent  = KeyDownEvent
                                , Key          = Key.J
                                , KeyModifiers = KeyModifiers.Control
                              });
        await Task.Delay(100);
        checks["EffectiveShortcutDispatchRetainsDirtyTab"] = _items.Count == count + 1 && Documents.Contains(tab) && tab.Session.Text == dirty;
        operation = _sharedCommands.ExecuteAsync("application.shortcuts");
        dialog = OwnedWindows.OfType<WorkbenchShortcutWindow>().Single();
        ClickShortcutButton(dialog, "Reset defaults");
        ClickShortcutButton(dialog, "Apply");
        await operation;
        checks["ShortcutResetApplyRestoresDefaults"] = _shortcutBindings["document.new"] == "Ctrl+N"
                                                       && new KeyboardShortcutStore(_paths.Root).Load().Overrides.Count == 0;
        checks["ShortcutEditsDoNotSaveDocuments"] = tab.Session.IsDirty && await File.ReadAllTextAsync(tab.Session.Path!) == saved;
        return checks;
    }

    private static void ClickShortcutButton(Window dialog, string label)
    {
        dialog.GetLogicalDescendants().OfType<Button>().Single(button => Equals(button.Content, label))
              .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
}
