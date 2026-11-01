using Avalonia.Input;
using Avalonia.Interactivity;
using AvaloniaEdit.Editing;
using Axiom.Core;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private readonly MarkdownListEditService _listEditing = new();

    private void WireAuthoringInput(EditorTab tab)
    {
        tab.Editor.TextArea.AddHandler(KeyDownEvent, (_, eventArgs) =>
        {
            var editor = tab.Editor;
            var eligible = ReferenceEquals(Current, tab) && !_busy && !_closing && !editor.IsReadOnly
                && editor.TextArea.IsKeyboardFocusWithin && editor.TextArea.Selection is not RectangleSelection;
            var gesture = WorkbenchAuthoringKeys.Resolve(eventArgs.Key, eventArgs.KeyModifiers, eligible);
            if (gesture is null) return;
            var result = gesture.Value switch
            {
                WorkbenchAuthoringGesture.HardBreak => new MarkdownEditService().Apply(editor.Text, editor.SelectionStart, editor.SelectionLength, MarkdownEditKind.HardBreak)
              , WorkbenchAuthoringGesture.DeleteListItems => _listEditing.DeleteItems(editor.Text, editor.SelectionStart, editor.SelectionLength)
              , _ => _listEditing.Apply(editor.Text, editor.SelectionStart, editor.SelectionLength, ListEditKind(gesture.Value))
            };
            if (!result.Changed) return;
            eventArgs.Handled = true;
            using (editor.Document.RunUpdate()) editor.Document.Replace(0, editor.Document.TextLength, result.Text);
            editor.Select(result.SelectionStart, result.SelectionLength);
            editor.TextArea.Caret.BringCaretToView();
            _status.Text = "Markdown input applied. Undo restores the previous source.";
        }, RoutingStrategies.Tunnel);
    }

    private static MarkdownListEditKind ListEditKind(WorkbenchAuthoringGesture gesture)
    {
        return gesture switch
        {
            WorkbenchAuthoringGesture.ContinueList => MarkdownListEditKind.Continue
          , WorkbenchAuthoringGesture.IndentList   => MarkdownListEditKind.Indent
          , WorkbenchAuthoringGesture.OutdentList  => MarkdownListEditKind.Outdent
          , _ => throw new ArgumentOutOfRangeException(nameof(gesture))
        };
    }
}
