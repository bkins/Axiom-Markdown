using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyDensityForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var path = Path.Combine(root, "Density.md");
        const string saved = "# Density\n\nRetained source\n";
        await File.WriteAllTextAsync(path, saved);
        await OpenAsync(path);
        var tab = Current!;
        tab.Editor.AppendText("\nretained unsaved source");
        tab.Editor.Select(3, 4);
        var source = tab.Session.Text;
        var document = tab.Editor.Document;
        var caret = tab.Editor.CaretOffset;
        var selection = tab.Editor.SelectionStart;
        var before = _preferences;
        checks["NormalDensityStartsWithOriginalToolbarAndTabValues"] = !_preferences.CompactWorkbench
            && _commandBar.Padding == new Thickness(6, 3) && _tabs.FontSize == 14;
        await _sharedCommands.ExecuteAsync("view.mode.compact");
        checks["ViewToggleAppliesAndPersistsSharedCompactDensity"] = _preferences.CompactWorkbench && _commandBar.Padding == new Thickness(4, 1)
            && _tabs.FontSize == 12 && new EditorPreferencesStore(_paths.Root).Load().CompactWorkbench;
        UpdateLayout();
        checks["CompactTopToolbarRetainsUsableActualHitTargets"] = VisibleDensityButtonsForReview().All(button => button.Bounds.Width >= 28 && button.Bounds.Height >= 28
            && button.MinWidth >= 28 && button.MinHeight >= 28) && VisibleDensityButtonsForReview().Any();
        _preferences = _preferences with { ToolbarOnSide = true };
        ApplyPreferences();
        UpdateLayout();
        checks["SideToolbarUsesTheSameCompactTargets"] = _sideCommandHost.IsVisible && _preferences.CompactWorkbench
            && VisibleDensityButtonsForReview().Any() && VisibleDensityButtonsForReview().All(button => button.MinWidth == 28 && button.MinHeight == 28
                && button.Bounds.Width >= 28 && button.Bounds.Height >= 28);
        var settings = ShowEditorSettingsAsync();
        var dialog = await WaitForLinkDialogForReviewAsync<WorkbenchSettingsWindow>();
        dialog.DensityField!.IsChecked = false;
        ClickLinkChoiceForReview(dialog, "Cancel");
        await settings;
        checks["SettingsCancelRetainsCompactPreferenceAndPlacement"] = _preferences.CompactWorkbench && _preferences.ToolbarOnSide
            && new EditorPreferencesStore(_paths.Root).Load().CompactWorkbench;
        settings = ShowEditorSettingsAsync();
        dialog = await WaitForLinkDialogForReviewAsync<WorkbenchSettingsWindow>();
        dialog.DensityField!.IsChecked = false;
        dialog.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await settings;
        checks["SettingsApplyRestoresNormalDensityAndPersistsIt"] = !_preferences.CompactWorkbench && _commandBar.Padding == new Thickness(6, 3)
            && !new EditorPreferencesStore(_paths.Root).Load().CompactWorkbench && _tabs.FontSize == 14 && _preferences.ToolbarOnSide
            && VisibleDensityButtonsForReview().All(button => button.MinWidth == 30 && button.MinHeight == 30);
        _preferences = _preferences with { ToolbarOnSide = false };
        ApplyPreferences();
        await _sharedCommands.ExecuteAsync("view.mode.compact");
        await _sharedCommands.ExecuteAsync("view.mode.compact");
        checks["RepeatedTogglesReturnToTheNormalTopToolbar"] = !_preferences.CompactWorkbench && !_preferences.ToolbarOnSide
            && _commandBar.Padding == new Thickness(6, 3) && _tabs.FontSize == 14;
        checks["DensityPreservesOtherPresentationAndEditorChoices"] = _preferences.CompactTitleBar == before.CompactTitleBar && _preferences.MenuStyle == before.MenuStyle
            && _preferences.FontSize == before.FontSize && _preferences.WordWrap == before.WordWrap && _preferences.ToolbarCommands == before.ToolbarCommands;
        checks["DensityDoesNotChangeCaretSelectionDirtySourceUndoOrSavedBytes"] = ReferenceEquals(Current, tab) && ReferenceEquals(document, tab.Editor.Document)
            && tab.Session.Text == source && tab.Session.IsDirty && tab.Editor.CanUndo && tab.Editor.CaretOffset == caret
            && tab.Editor.SelectionStart == selection && tab.Editor.SelectionLength == 4 && await File.ReadAllTextAsync(path) == saved;
        return checks;
    }

    private IEnumerable<Button> VisibleDensityButtonsForReview()
    {
        return _toolbarControls.Values.OfType<Button>().Where(button => button.IsVisible && button.Parent is not null);
    }
}
