using Avalonia;
using AvaloniaEdit;
using AvaloniaEdit.Editing;

namespace Axiom.Ui;

public sealed class WorkbenchEditorContextSession
{
    private readonly TextEditor _editor;
    private readonly Func<bool> _canUse;
    private readonly Func<bool> _unchanged;
    private readonly Selection _selection;
    private readonly TextViewPosition _caret;
    private readonly object _document;
    private bool _executed;

    public WorkbenchEditorContextSession(TextEditor editor, Func<bool> canUse)
    {
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(canUse);
        var document = editor.Document;
        var version = document.Version;
        _editor    = editor;
        _canUse    = canUse;
        _document  = document;
        _selection = editor.TextArea.Selection;
        _caret     = editor.TextArea.Caret.Position;
        _unchanged = () => ReferenceEquals(editor.Document, document) && ReferenceEquals(document.Version, version);
    }

    public static void ApplyPointerTarget(TextEditor editor, Point? point)
    {
        if (point is not { } location || editor.TextArea.TextView.GetPosition(location + editor.TextArea.TextView.ScrollOffset) is not { } position) return;
        var offset = editor.Document.GetOffset(position.Line, position.Column);
        var selected = editor.TextArea.Selection.Segments.Any(segment => offset >= segment.StartOffset && offset <= segment.EndOffset);
        if (!selected && offset != editor.CaretOffset) editor.Select(offset, 0);
    }

    public IWorkbenchCommandSource Wrap(IWorkbenchCommandSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        return new WorkbenchCommandSource(id => source.Find(id) is not { } command ? null : command with
        {
            Availability = () => IsCurrent() ? command.Availability() : new(false, "The context document changed; open its menu again.")
          , Execute      = async () =>
            {
                if (!IsCurrent()) return;
                RestoreSelection();
                if (!command.Availability().Enabled) return;
                _executed = true;
                await command.Execute();
            }
        });
    }

    public void ReturnFocus()
    {
        if (!_canUse() || !ReferenceEquals(_editor.Document, _document)) return;
        if (!_executed && _unchanged()) RestoreSelection();
        else _editor.TextArea.Focus();
    }

    private bool IsCurrent() => _canUse() && _unchanged();

    private void RestoreSelection()
    {
        _editor.TextArea.Focus();
        _editor.TextArea.Caret.Position = _caret;
        _editor.TextArea.Selection = _selection;
    }
}
