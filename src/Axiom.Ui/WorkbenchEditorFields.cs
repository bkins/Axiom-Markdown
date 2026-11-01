using Avalonia.Automation;
using Avalonia.Controls;

namespace Axiom.Ui;

public sealed class WorkbenchEditorFields : StackPanel
{
    public CheckBox CurrentLine { get; } = new() { Content = "Subtle current-line highlight" };
    public CheckBox NonPrinting { get; } = new() { Content = "Show spaces, tabs and line endings" };
    public NumericUpDown TabWidth { get; } = new()
    {
        Minimum   = 1
      , Maximum   = 8
      , Increment = 1
    };

    public WorkbenchEditorFields(WorkbenchEditorValues values)
    {
        Spacing = 10;
        AutomationProperties.SetName(TabWidth, "Editor tab width from 1 to 8");
        Children.Add(CurrentLine);
        Children.Add(NonPrinting);
        Children.Add(new TextBlock { Text = "Tab width (1–8 columns)" });
        Children.Add(TabWidth);
        SetValues(values);
    }

    public void SetValues(WorkbenchEditorValues values)
    {
        CurrentLine.IsChecked = values.HighlightCurrentLine;
        NonPrinting.IsChecked = values.ShowNonPrintingCharacters;
        TabWidth.Value        = values.TabWidth;
    }

    public WorkbenchEditorValues Read()
    {
        if (TabWidth.Value is not { } width || width is < 1 or > 8 || width != decimal.Truncate(width))
        {
            throw new ArgumentException("Choose a whole-number tab width from 1 to 8.");
        }
        return new(CurrentLine.IsChecked == true, NonPrinting.IsChecked == true, (int)width);
    }
}
