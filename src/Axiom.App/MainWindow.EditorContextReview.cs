using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using AvaloniaEdit;
using AvaloniaEdit.Editing;
using AvaloniaEdit.Rendering;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyEditorContextForReviewAsync(string root)
    {
        var checks = new Dictionary<string, bool>();
        var workspace = Path.Combine(root, "workspace");
        Directory.CreateDirectory(workspace);
        var path = Path.Combine(workspace, "Context.md");
        const string saved = "# Axiom Context\n\none two three\nfour five six\n";
        await File.WriteAllTextAsync(path, saved);
        await SetFolderAsync(workspace);
        await OpenAsync(path);
        var tab = Current!;
        tab.Editor.AppendText("\nworking edit\n");
        var source = tab.Session.Text;
        var document = tab.Editor.Document;
        tab.Editor.Select(2, 5);
        UpdateLayout();
        tab.Editor.TextArea.TextView.EnsureVisualLines();
        var inside = tab.Editor.TextArea.TextView.GetVisualPosition(new TextViewPosition(1, 5), VisualYPosition.LineMiddle)
            - tab.Editor.TextArea.TextView.ScrollOffset;
        WorkbenchEditorContextSession.ApplyPointerTarget(tab.Editor, inside);
        checks["PointerContextInsideSelectionRetainsTheSelectedText"] = tab.Editor.SelectedText == "Axiom";
        var outside = tab.Editor.TextArea.TextView.GetVisualPosition(new TextViewPosition(3, 5), VisualYPosition.LineMiddle)
            - tab.Editor.TextArea.TextView.ScrollOffset;
        WorkbenchEditorContextSession.ApplyPointerTarget(tab.Editor, outside);
        checks["PointerContextOutsideSelectionUsesItsActualSourcePosition"] = tab.Editor.SelectionLength == 0
            && tab.Editor.CaretOffset == tab.Editor.Document.GetOffset(3, 5);
        tab.Editor.Select(2, 5);
        Activate();
        tab.Editor.TextArea.Focus();
        tab.Editor.RaiseEvent(new KeyEventArgs { RoutedEvent = KeyDownEvent, Key = Key.F10, KeyModifiers = KeyModifiers.Shift });
        checks["KeyboardContextDefersOpeningUntilTheGestureIsReleased"] = ReferenceEquals(_keyboardContextTarget, tab.Editor) && _keyboardContextMenu is null;
        tab.Editor.RaiseEvent(new KeyEventArgs { RoutedEvent = KeyUpEvent, Key = Key.F10, KeyModifiers = KeyModifiers.Shift });
        await Task.Delay(100);
        var menu = _keyboardContextMenu ?? throw new IOException("The owned keyboard context menu did not open.");
        checks["ActualKeyboardMenuUsesTheSevenApplicableGroups"] = menu.IsOpen && menu.Items.OfType<MenuItem>().Select(group => group.Header?.ToString())
            .SequenceEqual(new[] { "History", "Clipboard", "Format", "Paragraph", "Lists", "Insert", "Search" });
        checks["UnsupportedImageActionsAreAbsentRatherThanPlaceholderCommands"] = ContextActionsForReview(menu).All(item =>
            WorkbenchCommandPresenter.GetCommandId(item) is not "editor.insertImage" and not "editor.pasteImage");
        ContextActionForReview(menu, "editor.format.bold").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        await WaitForCurrentOperationAsync();
        menu.Close();
        checks["GroupedFormattingChangesOnlyTheCapturedSelection"] = tab.Session.Text == source.Replace("Axiom", "**Axiom**", StringComparison.Ordinal)
            && ReferenceEquals(tab.Editor.Document, document);
        menu = BuildEditorContextMenu(tab.Editor);
        ContextActionForReview(menu, "editor.undo").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        await WaitForCurrentOperationAsync();
        checks["GroupedUndoRestoresThePriorDirtyBufferInOneStep"] = tab.Session.Text == source && tab.Session.IsDirty;
        var stale = BuildEditorContextMenu(tab.Editor);
        tab.Editor.AppendText("stale source guard");
        var changed = tab.Session.Text;
        ContextActionForReview(stale, "editor.format.bold").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        await Task.Delay(25);
        checks["StaleContextCannotEditAChangedSourceVersion"] = tab.Session.Text == changed;
        tab.Editor.Undo();
        stale = BuildEditorContextMenu(tab.Editor);
        await NewAsync();
        var other = Current!;
        ContextActionForReview(stale, "editor.format.bold").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        await Task.Delay(25);
        checks["ContextCannotRetargetAnActionToAnotherTab"] = ReferenceEquals(Current, other) && other.Session.Text.Length == 0 && tab.Session.Text == source;
        _tabs.SelectedItem = tab;
        Activate();
        tab.Editor.TextArea.Focus();
        await Task.Delay(75);
        UpdateLayout();
        var rectangle = new RectangleSelection(tab.Editor.TextArea, new TextViewPosition(3, 2), new TextViewPosition(4, 5));
        tab.Editor.TextArea.Caret.Position = rectangle.EndPosition;
        tab.Editor.TextArea.Selection = rectangle;
        menu = BuildEditorContextMenu(tab.Editor);
        var closedEvent = false;
        var busyAtClose = false;
        var currentAtClose = false;
        var sameVersionAtClose = false;
        var capturedVersion = tab.Editor.Document.Version;
        menu.Closed += (_, _) =>
        {
            closedEvent = true;
            busyAtClose = _busy;
            currentAtClose = ReferenceEquals(Current, tab);
            sameVersionAtClose = ReferenceEquals(tab.Editor.Document.Version, capturedVersion);
        };
        menu.Open(tab.Editor);
        await Task.Delay(75);
        checks["RectangleMenuStaysOpenUntilItsExplicitDismissal"] = menu.IsOpen;
        tab.Editor.Select(0, 0);
        menu.Close();
        await Task.Delay(50);
        await File.WriteAllTextAsync(Path.Combine(root, "rectangle-context.json"), JsonSerializer.Serialize(new
        {
            ClosedEvent = closedEvent
          , BusyAtClose = busyAtClose
          , CurrentAtClose = currentAtClose
          , SameVersionAtClose = sameVersionAtClose
          , ExpectedStart = rectangle.StartPosition.ToString()
          , ExpectedEnd   = rectangle.EndPosition.ToString()
          , ActualType    = tab.Editor.TextArea.Selection.GetType().Name
          , ActualStart   = tab.Editor.TextArea.Selection.StartPosition.ToString()
          , ActualEnd     = tab.Editor.TextArea.Selection.EndPosition.ToString()
          , SameInstance  = ReferenceEquals(tab.Editor.TextArea.Selection, rectangle)
          , Focus         = tab.Editor.IsKeyboardFocusWithin
          , CurrentTarget = ReferenceEquals(Current, tab)
          , SourceRetained = tab.Session.Text == source
        }));
        checks["DismissalRestoresRectangleAndEditorFocusWithoutEditingSource"] = ReferenceEquals(tab.Editor.TextArea.Selection, rectangle)
            && tab.Editor.IsKeyboardFocusWithin && tab.Session.Text == source;
        tab.Editor.Select(2, 5);
        menu = BuildEditorContextMenu(tab.Editor);
        ContextActionForReview(menu, "editor.selectAll").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        await WaitForCurrentOperationAsync();
        checks["AnExecutedSelectAllKeepsItsNewSelection"] = tab.Editor.SelectedText == source;
        checks["ContextWorkflowsRetainSavedBytesDirtySourceDocumentAndUndo"] = tab.Session.Text == source && tab.Session.IsDirty
            && ReferenceEquals(tab.Editor.Document, document) && tab.Editor.CanUndo && await File.ReadAllTextAsync(path) == saved;
        await File.WriteAllTextAsync(Path.Combine(root, "invariant-files.json"), JsonSerializer.Serialize(new[]
        {
            new { Path = path, Sha256 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(saved))) }
        }));
        return checks;
    }

    private static IEnumerable<MenuItem> ContextActionsForReview(ContextMenu menu)
    {
        return menu.Items.OfType<MenuItem>().SelectMany(group => group.Items.OfType<MenuItem>());
    }

    private static MenuItem ContextActionForReview(ContextMenu menu, string id)
    {
        return ContextActionsForReview(menu).Single(item => WorkbenchCommandPresenter.GetCommandId(item) == id);
    }
}
