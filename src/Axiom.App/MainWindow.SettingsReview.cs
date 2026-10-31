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
            checks["SharedSettingsRetainEditorState"] = ReferenceEquals(Current, tab) && tab.Session.Text == text && tab.Session.IsDirty == dirty
                                                       && tab.Editor.CaretOffset == caret && tab.Editor.CanUndo == undo;
        }
        finally
        {
            _preferences = previous;
            ApplyPreferences();
        }
        return checks;
    }
}
