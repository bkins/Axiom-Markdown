using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using AvaloniaEdit;
using AvaloniaEdit.Editing;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchEditorContextTests
{
    [AvaloniaFact]
    public async Task BusyExecutionGuardDoesNotDiscardTheCurrentDismissedSelection()
    {
        var editor = new TextEditor { Text = "selected text" };
        editor.Select(0, 8);
        var session = new WorkbenchEditorContextSession(editor, () => true, () => false);
        var source = session.Wrap(new WorkbenchCommandSource(id => new(id, "Action", () => throw new InvalidOperationException("Busy action executed."), () => WorkbenchCommandAvailability.Available)));
        editor.Select(0, 0);
        Assert.False(await source.ExecuteAsync("editor.copy"));
        session.ReturnFocus();
        Assert.Equal("selected", editor.SelectedText);
    }

    [AvaloniaFact]
    public async Task CapturedSelectionIsRestoredForExecutionAndAnExecutedSelectionCommandIsNotUndoneOnDismissal()
    {
        var editor = new TextEditor { Text = "selected text" };
        editor.Select(0, 8);
        var session = new WorkbenchEditorContextSession(editor, () => true);
        var calls = 0;
        var source = session.Wrap(new WorkbenchCommandSource(id => new(id, "Select all", () =>
        {
            Assert.Equal("selected", editor.SelectedText);
            calls++;
            editor.SelectAll();
            return Task.CompletedTask;
        }, () => WorkbenchCommandAvailability.Available)));
        editor.Select(5, 0);
        Assert.True(await source.ExecuteAsync("editor.selectAll"));
        session.ReturnFocus();
        Assert.Equal(1, calls);
        Assert.Equal(editor.Text, editor.SelectedText);
    }

    [AvaloniaFact]
    public async Task SourceEditsAndHostTargetChangesInvalidateCapturedCommands()
    {
        var editor = new TextEditor { Text = "source" };
        var current = true;
        var calls = 0;
        var session = new WorkbenchEditorContextSession(editor, () => current);
        var source = session.Wrap(new WorkbenchCommandSource(id => new(id, "Action", () =>
        {
            calls++;
            return Task.CompletedTask;
        }, () => WorkbenchCommandAvailability.Available)));
        current = false;
        Assert.False(await source.ExecuteAsync("editor.copy"));
        current = true;
        editor.AppendText(" changed");
        Assert.False(await source.ExecuteAsync("editor.copy"));
        editor.Undo();
        Assert.False(await source.ExecuteAsync("editor.copy"));
        Assert.Equal(0, calls);
    }

    [AvaloniaFact]
    public void DismissalRestoresTheActualRectangularSelectionWithoutChangingTextOrUndo()
    {
        var editor = new TextEditor { Text = "first line\nsecond line" };
        var rectangle = new RectangleSelection(editor.TextArea, new TextViewPosition(1, 3), new TextViewPosition(2, 5));
        editor.TextArea.Caret.Position = rectangle.EndPosition;
        editor.TextArea.Selection = rectangle;
        var session = new WorkbenchEditorContextSession(editor, () => true);
        editor.Select(0, 0);
        session.ReturnFocus();
        Assert.Same(rectangle, editor.TextArea.Selection);
        Assert.Equal("first line\nsecond line", editor.Text);
        Assert.False(editor.CanUndo);
    }

    [AvaloniaFact]
    public void AbsentCommandsAndTheirEmptyGroupsAreOmittedWhileRegisteredDisabledActionsRemain()
    {
        var editor = new TextEditor { Text = "source" };
        var source = new WorkbenchCommandSource(id => id == "editor.format.bold"
            ? new(id, "Bold", () => Task.CompletedTask, () => new(false, "Host policy blocks this action.")) : null);
        var menu = WorkbenchEditorContextMenu.Create(source, new(editor, () => true));
        var format = Assert.IsType<MenuItem>(Assert.Single(menu.Items));
        Assert.Equal("Format", format.Header);
        var bold = Assert.IsType<MenuItem>(Assert.Single(format.Items));
        Assert.False(bold.IsEnabled);
        Assert.Contains("Host policy", ToolTip.GetTip(bold)?.ToString());
    }

    [AvaloniaFact]
    public void ClipboardReviewAppearsOnlyWhenTheHostRegistersIt()
    {
        var editor = new TextEditor { Text = "source" };
        var source = new WorkbenchCommandSource(id => id == "editor.reviewPaste"
            ? new(id, "Review clipboard paste", () => Task.CompletedTask, () => WorkbenchCommandAvailability.Available) : null);
        var menu = WorkbenchEditorContextMenu.Create(source, new(editor, () => true));
        var group = Assert.IsType<MenuItem>(Assert.Single(menu.Items));
        Assert.Equal("Clipboard", group.Header);
        var action = Assert.IsType<MenuItem>(Assert.Single(group.Items));
        Assert.Equal("editor.reviewPaste", WorkbenchCommandPresenter.GetCommandId(action));
    }
}
