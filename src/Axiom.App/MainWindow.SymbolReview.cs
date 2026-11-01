using Avalonia.Input;
using Axiom.Core;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifySymbolsForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var path = Path.Combine(root, "Symbols.md");
        const string saved = "# Symbols\nreplace\n";
        await File.WriteAllTextAsync(path, saved);
        await OpenAsync(path);
        var tab = Current!;
        tab.Editor.AppendText("unsaved");
        tab.Editor.Select(10, 7);
        var source = tab.Session.Text;
        var operation = _sharedCommands.ExecuteAsync("editor.insertSymbol");
        await Task.Delay(100);
        var picker = OwnedWindows.OfType<WorkbenchUnicodeWindow>().Single();
        picker.Search.Focus();
        picker.Search.RaiseEvent(new TextInputEventArgs { RoutedEvent = TextInputEvent, Text = "warning" });
        await Task.Delay(100);
        checks["RoutedSearchFindsOriginalCatalogSymbol"] = picker.Search.Text == "warning" && picker.Choices.ItemCount == 1;
        picker.RaiseEvent(new KeyEventArgs { RoutedEvent = KeyDownEvent, Key = Key.Enter });
        await operation;
        checks["KeyboardInsertReplacesCapturedSelectionWithCompleteGlyph"] = tab.Session.Text == source.Remove(10, 7).Insert(10, "⚠️")
            && tab.Editor.CaretOffset == 12 && tab.Editor.SelectionLength == 0 && tab.Editor.TextArea.IsKeyboardFocusWithin;
        tab.Editor.Undo();
        checks["SingleUndoRestoresDirtySourceWithoutSaving"] = tab.Session.Text == source && tab.Session.IsDirty && await File.ReadAllTextAsync(path) == saved;
        tab.Editor.Select(10, 7);
        var caret = tab.Editor.CaretOffset;
        operation = _sharedCommands.ExecuteAsync("editor.insertSymbol");
        await Task.Delay(100);
        picker = OwnedWindows.OfType<WorkbenchUnicodeWindow>().Single();
        picker.RaiseEvent(new KeyEventArgs { RoutedEvent = KeyDownEvent, Key = Key.Escape });
        await operation;
        checks["EscapeCancelPreservesSourceCaretAndSelection"] = tab.Session.Text == source && tab.Editor.CaretOffset == caret && tab.Editor.SelectionLength == 7;
        operation = _sharedCommands.ExecuteAsync("editor.insertSymbol");
        await Task.Delay(100);
        picker = OwnedWindows.OfType<WorkbenchUnicodeWindow>().Single();
        tab.Editor.AppendText(" changed while picker open");
        var changed = tab.Session.Text;
        picker.Search.Text = "warning";
        await Task.Delay(50);
        picker.RaiseEvent(new KeyEventArgs { RoutedEvent = KeyDownEvent, Key = Key.Enter });
        await operation;
        checks["ChangedBufferRejectsStaleInsertion"] = tab.Session.Text == changed && _status.Text!.Contains("Document changed", StringComparison.Ordinal);
        tab.Editor.Text = DocumentIdCodec.Enroll("body", Guid.NewGuid());
        tab.Editor.Select(0, 0);
        var identitySource = tab.Session.Text;
        await _sharedCommands.ExecuteAsync("editor.insertSymbol");
        checks["IdentitySelectionCannotOpenOrMutate"] = !OwnedWindows.OfType<WorkbenchUnicodeWindow>().Any() && tab.Session.Text == identitySource;
        tab.Editor.Select(tab.Editor.Document.TextLength, 0);
        tab.Editor.IsReadOnly = true;
        await _sharedCommands.ExecuteAsync("editor.insertSymbol");
        checks["ReadOnlyEditorCannotOpenOrMutate"] = !OwnedWindows.OfType<WorkbenchUnicodeWindow>().Any() && tab.Session.Text == identitySource;
        tab.Editor.IsReadOnly = false;
        return checks;
    }
}
