using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using AvaloniaEdit;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchEditorSettingsTests
{
    [AvaloniaFact]
    public async Task ResetIsStagedAndCancelKeepsAppearanceToolbarAndHostChoicesIndependent()
    {
        var owner = new Window();
        owner.Show();
        try
        {
            var appearance = new WorkbenchAppearanceValues("Dark", "Rounded", 24, false, false);
            var editor = new WorkbenchEditorValues(false, true, 7);
            var window = new WorkbenchSettingsWindow("Settings", appearance);
            window.ConfigureEditor(editor);
            window.ConfigureToolbar([new("save", "Save", "Save")], "save", new("save", WorkbenchToolbarPlacement.Side));
            var hostChoice = new CheckBox { IsChecked = true };
            window.Body.Children.Add(hostChoice);
            window.ConfigureEditorReset(15, true, new(true, false, 4));
            var applied = false;
            window.ApplySelection = _ => applied = true;
            var result = window.ShowDialog<object?>(owner);
            window.GetLogicalDescendants().OfType<Button>().Single(button => Equals(button.Content, "Reset editor defaults"))
                  .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(new WorkbenchEditorValues(true, false, 4), window.EditorFields!.Read());
            Assert.Equal(15, window.Fields.FontSize.Value);
            Assert.True(window.Fields.WordWrap.IsChecked);
            Assert.Equal("Dark", window.Fields.ThemeSelector.SelectedItem);
            Assert.Equal("Rounded", window.Fields.MenuStyle.SelectedItem);
            Assert.False(window.Fields.CompactTitleBar.IsChecked);
            Assert.True(hostChoice.IsChecked);
            Assert.Equal(WorkbenchToolbarPlacement.Side, window.ToolbarSettings!.Placement);
            window.GetLogicalDescendants().OfType<Button>().Single(button => Equals(button.Content, "Cancel"))
                  .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Null(await result);
            Assert.False(applied);
            Assert.Equal(new WorkbenchEditorValues(false, true, 7), editor);
        }
        finally
        {
            owner.Close();
        }
    }

    [AvaloniaFact]
    public void ApplyingVisualOptionsKeepsTheDocumentSelectionUndoAndLineEndings()
    {
        const string source = "first \t\r\nsecond\nlast";
        var editor = new TextEditor { Text = source };
        editor.AppendText(" unsaved");
        editor.Select(2, 4);
        var document = editor.Document;
        var caret = editor.CaretOffset;
        var text = editor.Text;
        WorkbenchEditorAppearance.Apply(editor, 40, false, new(false, true, 8));
        WorkbenchEditorAppearance.Apply(editor, 8, true, new(true, false, 1));
        Assert.Same(document, editor.Document);
        Assert.Equal(text, editor.Text);
        Assert.Equal(caret, editor.CaretOffset);
        Assert.Equal(4, editor.SelectionLength);
        Assert.True(editor.CanUndo);
        Assert.Equal(1, editor.Options.IndentationSize);
        Assert.True(editor.Options.HighlightCurrentLine);
        Assert.False(editor.Options.ShowSpaces);
        Assert.False(editor.Options.ShowTabs);
        var marker = Assert.Single(editor.TextArea.TextView.ElementGenerators.OfType<WorkbenchEndOfLineElementGenerator>());
        Assert.False(marker.Enabled);
        Assert.Equal(0, marker.ConstructElement(0).DocumentLength);
        editor.Undo();
        Assert.Equal(source, editor.Text);
    }

    [AvaloniaFact]
    public void FractionalOrMissingTabWidthIsRejected()
    {
        var fields = new WorkbenchEditorFields(new(true, false, 4));
        fields.TabWidth.Value = 1.5m;
        Assert.Throws<ArgumentException>(() => fields.Read());
        fields.TabWidth.Value = null;
        Assert.Throws<ArgumentException>(() => fields.Read());
    }
}
