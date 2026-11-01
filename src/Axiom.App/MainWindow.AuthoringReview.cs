using Avalonia.Input;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal IReadOnlyDictionary<string, bool> VerifyAuthoringInputForReview()
    {
        var checks = new Dictionary<string, bool>();
        VerifyAuthoringKeyForReview(checks, "UnorderedEnterAndUndo", "- item", 6, 0, Key.Enter, KeyModifiers.None, "- item\n- ");
        VerifyAuthoringKeyForReview(checks, "OrderedEnterCrLfAndUndo", "1. one\r\n2. two", 14, 0, Key.Enter, KeyModifiers.None, "1. one\r\n2. two\r\n3. ");
        VerifyAuthoringKeyForReview(checks, "TaskEnterResetsCheckboxAndUndo", "- [x] done", 10, 0, Key.Enter, KeyModifiers.None, "- [x] done\n- [ ] ");
        VerifyAuthoringKeyForReview(checks, "BlankListExitsAndUndo", "- ", 2, 0, Key.Enter, KeyModifiers.None, "");
        VerifyAuthoringKeyForReview(checks, "OrderedTabNestsAndUndo", "1. Parent\n2. Child", 18, 0, Key.Tab, KeyModifiers.None, "1. Parent\n   1. Child");
        VerifyAuthoringKeyForReview(checks, "ShiftTabOutdentsAndUndo", "1. Parent\n   1. Child", 21, 0, Key.Tab, KeyModifiers.Shift, "1. Parent\n2. Child");
        VerifyAuthoringKeyForReview(checks, "DeleteWholeOrderedItemRenumbersAndUndo", "1. one\n2. two\n3. three", 7, 7, Key.Delete, KeyModifiers.None, "1. one\n2. three");
        VerifyAuthoringKeyForReview(checks, "BackspaceWholeOrderedItemRenumbersAndUndo", "1. one\n2. two\n3. three", 7, 7, Key.Back, KeyModifiers.None, "1. one\n2. three");
        VerifyAuthoringKeyForReview(checks, "ShiftEnterHardBreakAndUndo", "paragraph", 9, 0, Key.Enter, KeyModifiers.Shift, "paragraph  \n");
        VerifyAuthoringKeyForReview(checks, "ShiftEnterInsideCodeStaysLiteral", "```text\nexample\n```", 15, 0, Key.Enter, KeyModifiers.Shift, "```text\nexample\n\n```");
        return checks;
    }

    private void VerifyAuthoringKeyForReview(IDictionary<string, bool> checks
                                           , string                    name
                                           , string                    source
                                           , int                       start
                                           , int                       length
                                           , Key                       key
                                           , KeyModifiers              modifiers
                                           , string                    expected)
    {
        var tab = Current!;
        var editor = tab.Editor;
        editor.Text = source;
        editor.Document.UndoStack.ClearAll();
        editor.Select(start, length);
        editor.TextArea.Focus();
        editor.TextArea.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent  = KeyDownEvent
          , Key          = key
          , KeyModifiers = modifiers
        });
        var applied = editor.Text == expected && editor.CanUndo && tab.Session.Text == expected;
        editor.Undo();
        checks[name] = applied && editor.Text == source && tab.Session.Text == source && !editor.CanUndo;
    }
}
