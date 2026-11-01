using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyEditorOptionsForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var path = Path.Combine(root, "Editor options.md");
        const string saved = "# Options\r\nfirst \tline\r\nlast\n";
        await File.WriteAllTextAsync(path, saved);
        await OpenAsync(path);
        var tab = Current!;
        tab.Editor.AppendText("unsaved");
        tab.Editor.Select(3, 4);
        var source = tab.Editor.Text;
        var document = tab.Editor.Document;
        var caret = tab.Editor.CaretOffset;
        var undo = tab.Editor.CanUndo;
        var before = _preferences;
        var operation = ShowEditorSettingsAsync();
        var dialog = OwnedWindows.OfType<WorkbenchSettingsWindow>().Single();
        dialog.Fields.FontSize.Value = 40;
        dialog.EditorFields!.CurrentLine.IsChecked = false;
        dialog.EditorFields.NonPrinting.IsChecked = true;
        dialog.EditorFields.TabWidth.Value = 8;
        checks["SettingsEditsAreStagedUntilApply"] = _preferences == before && tab.Editor.Options.HighlightCurrentLine
            && !tab.Editor.Options.ShowSpaces;
        dialog.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await operation;
        var applied = _preferences;
        var loaded = new EditorPreferencesStore(_paths.Root).Load();
        checks["ApplyPersistsEditorOptionsAndUpperFontBound"] = loaded == applied && loaded.FontSize == 40
            && !loaded.HighlightCurrentLine && loaded.ShowNonPrintingCharacters && loaded.TabWidth == 8;
        checks["AllVisualOptionsReachTheExistingEditor"] = tab.Editor.FontSize == 40 && !tab.Editor.Options.HighlightCurrentLine
            && tab.Editor.Options.ShowSpaces && tab.Editor.Options.ShowTabs && tab.Editor.Options.IndentationSize == 8
            && tab.Editor.TextArea.TextView.ElementGenerators.OfType<WorkbenchEndOfLineElementGenerator>().Single().Enabled;
        operation = ShowEditorSettingsAsync();
        dialog = OwnedWindows.OfType<WorkbenchSettingsWindow>().Single();
        ClickEditorOptionForReview(dialog, "Reset editor defaults");
        checks["ResetChangesOnlyDraftEditorValues"] = dialog.Fields.FontSize.Value == 15 && dialog.Fields.WordWrap.IsChecked == true
            && dialog.EditorFields!.Read() == new WorkbenchEditorValues(true, false, 4)
            && _preferences == applied && dialog.Fields.ThemeSelector.SelectedItem!.Equals(applied.Appearance.ToString())
            && dialog.ToolbarSettings!.Commands == applied.ToolbarCommands;
        ClickEditorOptionForReview(dialog, "Cancel");
        await operation;
        checks["ResetThenCancelRetainsPersistedOptions"] = _preferences == applied && new EditorPreferencesStore(_paths.Root).Load() == applied;
        operation = ShowEditorSettingsAsync();
        dialog = OwnedWindows.OfType<WorkbenchSettingsWindow>().Single();
        ClickEditorOptionForReview(dialog, "Reset editor defaults");
        dialog.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await operation;
        checks["ResetApplyPersistsDefaultsAndRetainsHostChoices"] = _preferences.FontSize == 15 && _preferences.WordWrap
            && _preferences.HighlightCurrentLine && !_preferences.ShowNonPrintingCharacters && _preferences.TabWidth == 4
            && _preferences.Appearance == before.Appearance && _preferences.MenuStyle == before.MenuStyle
            && _preferences.ToolbarCommands == before.ToolbarCommands && _preferences.ShowOutline == before.ShowOutline
            && _preferences.ShowFileNavigator == before.ShowFileNavigator && new EditorPreferencesStore(_paths.Root).Load() == _preferences;
        operation = ShowEditorSettingsAsync();
        dialog = OwnedWindows.OfType<WorkbenchSettingsWindow>().Single();
        dialog.Fields.FontSize.Value = 8;
        dialog.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await operation;
        checks["LowerFontBoundAppliesAndPersists"] = tab.Editor.FontSize == 8 && new EditorPreferencesStore(_paths.Root).Load().FontSize == 8;
        checks["SettingsRetainDocumentCaretSelectionDirtyAndUndo"] = ReferenceEquals(document, tab.Editor.Document)
            && ReferenceEquals(Current, tab) && tab.Editor.Text == source && tab.Session.IsDirty
            && tab.Editor.CaretOffset == caret && tab.Editor.SelectionLength == 4 && tab.Editor.CanUndo == undo;
        checks["MarkersNeverRewriteSavedOrUnsavedLineEndings"] = await File.ReadAllTextAsync(path) == saved && tab.Session.Text == source
            && tab.Editor.TextArea.TextView.ElementGenerators.OfType<WorkbenchEndOfLineElementGenerator>().Count() == 1;
        return checks;
    }

    private static void ClickEditorOptionForReview(Window window, string label)
    {
        window.GetLogicalDescendants().OfType<Button>().Single(button => Equals(button.Content, label))
              .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
}
