using Avalonia.Controls;
using Avalonia.Threading;

namespace Axiom.Ui;

public static class WorkbenchEditorContextMenu
{
    public static ContextMenu Create(IWorkbenchCommandSource commands, WorkbenchEditorContextSession session)
    {
        ArgumentNullException.ThrowIfNull(commands);
        ArgumentNullException.ThrowIfNull(session);
        var menu = new ContextMenu();
        var presenter = new WorkbenchCommandPresenter(session.Wrap(commands));
        Group("History", [("editor.undo", "Undo"), ("editor.redo", "Redo")]);
        Group("Clipboard", [("editor.cut", "Cut"), ("editor.copy", "Copy"), ("editor.paste", "Paste"), ("editor.reviewPaste", "Review clipboard paste…"), ("editor.selectAll", "Select all")]);
        MarkdownGroup("Format", "Bold", "Italic", "Strikethrough", "InlineCode", "Link");
        MarkdownGroup("Paragraph", "Paragraph", "Heading1", "Heading2", "Heading3");
        MarkdownGroup("Lists", "UnorderedList", "OrderedList", "TaskList");
        var insert = WorkbenchMarkdownActions.All.Where(action => action.Kind is "FencedCode" or "Table" or "HorizontalRule" or "Callout" or "HardBreak")
            .Select(action => (action.CommandId, action.Title));
        Group("Insert", insert.Concat([("editor.insertSymbol", "Symbol…"), ("editor.insertImage", "Image…"), ("editor.pasteImage", "Paste image…")]));
        Group("Search", [("editor.find", "Find and replace…")]);
        menu.Opened += (_, _) => presenter.Refresh();
        menu.Closed += (_, _) => Dispatcher.UIThread.Post(session.ReturnFocus, DispatcherPriority.Input);
        return menu;

        void MarkdownGroup(string title, params string[] kinds)
        {
            Group(title, WorkbenchMarkdownActions.All.Where(action => kinds.Contains(action.Kind)).Select(action => (action.CommandId, action.Title)));
        }

        void Group(string title, IEnumerable<(string Id, string Title)> actions)
        {
            var group = new MenuItem { Header = title };
            foreach (var action in actions)
            {
                if (presenter.CreateMenuItem(action.Id, action.Title) is { } item) group.Items.Add(item);
            }
            if (group.Items.Count > 0) menu.Items.Add(group);
        }
    }
}
