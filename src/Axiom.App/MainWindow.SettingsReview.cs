using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media.Imaging;
using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifySettingsForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var previous = _preferences;
        var tab = Current!;
        var text = tab.Session.Text;
        var dirty = tab.Session.IsDirty;
        var caret = tab.Editor.CaretOffset;
        var undo = tab.Editor.CanUndo;
        try
        {
            checks["SharedShellAndBodyComposition"] = Content is WorkbenchShell shell && ReferenceEquals(_workbench.Parent, shell);
            var operation = ShowEditorSettingsAsync();
            var dialog = OwnedWindows.OfType<WorkbenchSettingsWindow>().Single();
            await Task.Delay(150);
            dialog.Fields.ThemeSelector.SelectedItem = "Light";
            dialog.Fields.MenuStyle.SelectedItem = "Rounded";
            dialog.Fields.FontSize.Value = 17;
            dialog.Fields.WordWrap.IsChecked = false;
            dialog.UpdateLayout();
            using (var bitmap = new RenderTargetBitmap(new PixelSize((int)dialog.ClientSize.Width, (int)dialog.ClientSize.Height), new Vector(96, 96)))
            {
                bitmap.Render(dialog);
                bitmap.Save(Path.Combine(root, "shared-settings.png"), PngBitmapEncoderOptions.Default);
            }
            dialog.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await operation;
            var persisted = new EditorPreferencesStore(_paths.Root).Load();
            checks["SharedSettingsApplyAndPersistence"] = persisted == _preferences && persisted.Appearance == AppearancePreference.Light
                                                         && persisted.MenuStyle == MenuStyle.Rounded && persisted.FontSize == 17 && !persisted.WordWrap
                                                         && persisted.ToolbarCommands == previous.ToolbarCommands && persisted.ShowOutline == previous.ShowOutline;
            var applied = _preferences;
            operation = ShowEditorSettingsAsync();
            dialog = OwnedWindows.OfType<WorkbenchSettingsWindow>().Single();
            dialog.Fields.ThemeSelector.SelectedItem = "Dark";
            dialog.GetLogicalDescendants().OfType<Button>().Single(button => Equals(button.Content, "Cancel"))
                  .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await operation;
            checks["SharedSettingsCancelRetainsAppliedPreferences"] = _preferences == applied && new EditorPreferencesStore(_paths.Root).Load() == applied;
            checks["SharedPaletteTracksExplicitTheme"] = true;
            foreach (var appearance in new[] { AppearancePreference.Light, AppearancePreference.Dark })
            {
                _preferences = _preferences with { Appearance = appearance };
                ApplyPreferences();
                var palette = WorkbenchAppearance.Resolve(appearance.ToString(), ActualThemeVariant);
                checks["SharedPaletteTracksExplicitTheme"] &= Equals(Background, palette.Page) && Equals(Foreground, palette.Text)
                                                               && Equals(tab.Editor.Background, palette.Page) && Equals(_statusBar.BorderBrush, palette.Border);
            }
            var statusControls = _statusBar.GetLogicalDescendants().ToArray();
            checks["SharedStatusContributionsRetained"] = statusControls.Contains(_status) && statusControls.Contains(_statistics)
                                                          && statusControls.Contains(_recoveryStatus) && statusControls.Contains(_buildIdentity)
                                                          && !string.IsNullOrWhiteSpace(_buildIdentity.Text);
            checks["SharedSettingsRetainEditorState"] = ReferenceEquals(Current, tab) && tab.Session.Text == text && tab.Session.IsDirty == dirty
                                                       && tab.Editor.CaretOffset == caret && tab.Editor.CanUndo == undo;
            var formatMenu = _commandGroups.Single(group => Equals(group.Header, "F_ormat"));
            checks["SharedFormattingCatalogAvailable"] = WorkbenchMarkdownActions.All.All(contribution =>
                formatMenu.Items.OfType<MenuItem>().Any(item => Equals(item.Tag, contribution.CommandId))
                && _sharedCommands.Find(contribution.CommandId) is not null);
            var bodyOffset = tab.Editor.Text.IndexOf("Ordinary", StringComparison.Ordinal);
            tab.Editor.Select(bodyOffset, "Ordinary".Length);
            formatMenu.Items.OfType<MenuItem>().Single(item => Equals(item.Tag, "editor.format.strikethrough"))
                      .RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            await Task.Delay(100);
            var formatted = tab.Editor.Text.Contains("~~Ordinary~~", StringComparison.Ordinal);
            await _sharedCommands.ExecuteAsync("editor.undo");
            checks["SharedMenuCommandFormatsAndUndoRetainsSource"] = formatted && tab.Session.Text == text && tab.Session.IsDirty == dirty;
            var capturedFolder = _folder;
            var contextMenu = BuildExplorerContextMenu(null);
            var newFolder = contextMenu.Items.OfType<MenuItem>().Single(item => Equals(item.Tag, "workspace.manage.createfolder"));
            var ownedCount = OwnedWindows.Count;
            try
            {
                _folder = null;
                newFolder.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                checks["StaleExplorerContextCannotInvokeAgainstAnotherFolder"] = OwnedWindows.Count == ownedCount && !newFolder.IsEnabled;
            }
            finally
            {
                _folder = capturedFolder;
            }
            tab.Editor.CaretOffset = caret;
            var paletteOperation = _sharedCommands.ExecuteAsync("application.palette");
            var paletteWindow = OwnedWindows.OfType<WorkbenchCommandPaletteWindow>().Single();
            paletteWindow.Search.Text = "application.settings";
            await Task.Delay(50);
            var settingsAvailable = paletteWindow.Results.ItemCount == 1 && paletteWindow.RunButton.IsEnabled;
            paletteWindow.CancelButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await paletteOperation;
            checks["SharedPaletteSearchCancelRetainsEditorState"] = settingsAvailable && tab.Session.Text == text && tab.Session.IsDirty == dirty
                                                                     && tab.Editor.CaretOffset == caret;
            var previousFont = _preferences.FontSize;
            paletteOperation = _sharedCommands.ExecuteAsync("application.palette");
            paletteWindow = OwnedWindows.OfType<WorkbenchCommandPaletteWindow>().Single();
            paletteWindow.Search.Text = "view.fontLarger";
            await Task.Delay(50);
            paletteWindow.RunButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await paletteOperation;
            checks["SharedPaletteSelectionUsesHostCommand"] = _preferences.FontSize == previousFont + 1
                                                              && new EditorPreferencesStore(_paths.Root).Load().FontSize == _preferences.FontSize
                                                              && tab.Session.Text == text && tab.Session.IsDirty == dirty;


        }
        finally
        {
            _preferences = previous;
            ApplyPreferences();
        }
        return checks;
    }
}
