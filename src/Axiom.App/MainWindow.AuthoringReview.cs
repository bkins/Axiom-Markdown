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
        VerifyCodeColorForReview(checks);
        return checks;
    }

    private void VerifyCodeColorForReview(IDictionary<string, bool> checks)
    {
        var first = Current!;
        const string source = "# First\n\n```csharp\npublic class First { }\n```\n\n```python\npublic ignored\n```\n";
        first.Editor.Text = source;
        first.Editor.Document.UndoStack.ClearAll();
        RefreshCodeColoring(first);
        checks["CSharpFenceColorsOnlySupportedLanguage"] = first.CodeColorizer.Tokens.Any(token => source.Substring(token.Offset, token.Length) == "public")
            && first.CodeColorizer.Tokens.All(token => token.Offset < source.IndexOf("```python", StringComparison.Ordinal));
        var second = AddTab(_documents.NewDocument());
        const string other = "```cs\nprivate int value;\n```";
        second.Editor.Text = other;
        RefreshCodeColoring(second);
        checks["CodeColoringIsIsolatedPerTab"] = second.CodeColorizer.Tokens.Any(token => other.Substring(token.Offset, token.Length) == "private")
            && first.CodeColorizer.Tokens.Any(token => source.Substring(token.Offset, token.Length) == "public");
        second.Editor.Document.Insert(other.IndexOf("private", StringComparison.Ordinal), "// ");
        checks["EditingClearsStaleCodeTokens"] = second.CodeColorizer.Tokens.Count == 0;
        RefreshCodeColoring(second);
        checks["CodeTokensFollowEditedSource"] = second.CodeColorizer.Tokens.Any(token => token.Kind == "comment");
        second.Editor.Undo();
        RefreshCodeColoring(second);
        checks["CodeColoringPreservesUndo"] = second.Editor.Text == other && second.CodeColorizer.Tokens.Any(token => token.Kind == "keyword");
        _tabs.SelectedItem = first;
        RefreshCodeColoring(first);
        checks["ReturningToTabRestoresItsCodeColors"] = first.Editor.Text == source && first.CodeColorizer.Tokens.Any(token => token.Kind == "keyword");
    }

    internal async Task<bool> VerifyCodeColorTimerWithoutPreviewAsync()
    {
        var tab = Current!;
        var previewReady = _ready;
        try
        {
            _ready = false;
            tab.Editor.Text = "```cs\npublic class TimerTest {}\n```";
            await Task.Delay(600);
            return tab.CodeColorizer.Tokens.Any(token => tab.Editor.Text.Substring(token.Offset, token.Length) == "public");
        }
        finally
        {
            _ready = previewReady;
        }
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
