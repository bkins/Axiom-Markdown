using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyPaletteForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var tab = Current!;
        var source = tab.Session.Text;
        var dirty = tab.Session.IsDirty;
        var caret = tab.Editor.CaretOffset;
        var preferencesPath = Path.Combine(_paths.Root, "editor.json");
        var preferences = File.Exists(preferencesPath) ? await File.ReadAllTextAsync(preferencesPath) : null;
        var operation = _sharedCommands.ExecuteAsync("application.palette");
        var palette = OwnedWindows.OfType<WorkbenchCommandPaletteWindow>().Single();
        checks["ExcludedFeaturesHaveNoPaletteEntry"] = palette.Results.ItemsSource!.Cast<WorkbenchCommandPaletteEntry>()
            .All(entry => !entry.Id.Contains(".cp", StringComparison.OrdinalIgnoreCase));
        palette.Search.Text = "application.settings";
        await Task.Delay(100);
        checks["PaletteSearchFindsAvailableHostCommand"] = palette.Results.ItemCount == 1 && palette.RunButton.IsEnabled;
        palette.UpdateLayout();
        using (var bitmap = new RenderTargetBitmap(new PixelSize((int)palette.ClientSize.Width, (int)palette.ClientSize.Height), new Vector(96, 96)))
        {
            bitmap.Render(palette);
            bitmap.Save(Path.Combine(root, "palette.png"), PngBitmapEncoderOptions.Default);
        }
        palette.CancelButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await operation;
        checks["PaletteCancelRetainsBufferDirtyStateAndCaret"] = tab.Session.Text == source && tab.Session.IsDirty == dirty && tab.Editor.CaretOffset == caret;
        tab.Editor.Select(source.IndexOf("sample", StringComparison.Ordinal), "sample".Length);
        operation = _sharedCommands.ExecuteAsync("application.palette");
        palette = OwnedWindows.OfType<WorkbenchCommandPaletteWindow>().Single();
        palette.Search.Text = "editor.format.strikethrough";
        await Task.Delay(100);
        var selected = palette.Results.SelectedItem;
        var selectionStart = tab.Editor.SelectionStart;
        var selectionLength = tab.Editor.SelectionLength;
        palette.RunButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await operation;
        await File.WriteAllTextAsync(Path.Combine(root, "selection-diagnostic.json"), System.Text.Json.JsonSerializer.Serialize(new
        {
            Selected        = selected
          , SelectionStart  = selectionStart
          , SelectionLength = selectionLength
          , Text            = tab.Session.Text
          , Status          = _status.Text
          , Busy            = _busy
        }));
        checks["PaletteSelectionInvokesHostFormatting"] = tab.Session.Text.Contains("~~sample~~", StringComparison.Ordinal);
        await _sharedCommands.ExecuteAsync("editor.undo");
        tab.Editor.CaretOffset = caret;
        checks["PaletteUndoRestoresSourceWithoutSaving"] = tab.Session.Text == source && tab.Session.IsDirty == dirty
                                                           && await File.ReadAllTextAsync(tab.Session.Path!) == source;
        var persisted = File.Exists(preferencesPath) ? await File.ReadAllTextAsync(preferencesPath) : null;
        checks["PaletteDoesNotWritePreferences"] = persisted == preferences;
        return checks;
    }
}
