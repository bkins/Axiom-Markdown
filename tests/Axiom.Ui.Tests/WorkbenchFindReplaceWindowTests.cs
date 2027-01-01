using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using AvaloniaEdit;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchFindReplaceWindowTests
{
    [AvaloniaFact]
    public void FindWrapsAndNoMatchDoesNotChangeTheBuffer()
    {
        var editor = new TextEditor { Text = "one Two one" };
        var window = new WorkbenchFindReplaceWindow(editor, () => true);
        window.FindField.Text = "one";
        window.NextButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.Equal(0, editor.SelectionStart);
        window.NextButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.Equal(8, editor.SelectionStart);
        window.NextButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.Equal(0, editor.SelectionStart);
        Assert.Contains("wrapped", window.Status.Text);
        window.FindField.Text = "missing";
        window.NextButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.Equal("No match.", window.Status.Text);
        Assert.Equal("one Two one", editor.Text);
    }

    [AvaloniaFact]
    public void ReplaceAllIsOneUndoAndStaleDocumentIsNotMutated()
    {
        var editor = new TextEditor { Text = "one Two one" };
        var window = new WorkbenchFindReplaceWindow(editor, () => true);
        window.FindField.Text = "one";
        window.ReplaceField.Text = "three";
        window.ReplaceAllButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.Equal("three Two three", editor.Text);
        editor.Undo();
        Assert.Equal("one Two one", editor.Text);
        window.ReplaceAllButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.Equal("one Two one", editor.Text);
        Assert.Contains("changed", window.Status.Text);
    }

    [AvaloniaFact]
    public void ReplaceChangesTheSelectedMatchAndSelectsTheNext()
    {
        var editor = new TextEditor { Text = "one Two one" };
        var window = new WorkbenchFindReplaceWindow(editor, () => true);
        window.FindField.Text = "one";
        window.ReplaceField.Text = "three";
        window.NextButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        window.ReplaceButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.Equal("three Two one", editor.Text);
        Assert.Equal("one", editor.SelectedText);
        editor.Undo();
        Assert.Equal("one Two one", editor.Text);
    }

    [AvaloniaFact]
    public void HostContextGuardBlocksReplacement()
    {
        var editor = new TextEditor { Text = "source" };
        var window = new WorkbenchFindReplaceWindow(editor, () => false);
        window.FindField.Text = "source";
        window.ReplaceField.Text = "changed";
        window.ReplaceAllButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.Equal("source", editor.Text);
        Assert.Contains("changed", window.Status.Text);
    }

    [AvaloniaFact]
    public void HostProtectionCanRejectAReplacementWithoutEditing()
    {
        var editor = new TextEditor { Text = "protected marker" };
        var window = new WorkbenchFindReplaceWindow(editor, () => true, (source, updated) => !source.Contains("protected") || updated.Contains("protected"));
        window.FindField.Text = "protected";
        window.ReplaceField.Text = "changed";
        window.ReplaceAllButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.Equal("protected marker", editor.Text);
        Assert.Contains("protected", window.Status.Text);
    }
}
