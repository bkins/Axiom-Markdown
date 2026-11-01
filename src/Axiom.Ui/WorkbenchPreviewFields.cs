using Avalonia.Controls;

namespace Axiom.Ui;

public sealed class WorkbenchPreviewFields : StackPanel
{
    public CheckBox Navigation { get; } = new() { Content = "Show Go to editor navigation in Preview" };
    public CheckBox LineNumbers { get; } = new() { Content = "Show source line numbers beside Go to editor in Preview" };
    public CheckBox LineBreaks { get; } = new() { Content = "Preserve single line breaks in Preview and exports" };

    public WorkbenchPreviewFields(WorkbenchPreviewValues values)
    {
        Spacing = 10;
        Children.Add(Navigation);
        Children.Add(LineNumbers);
        Children.Add(LineBreaks);
        Navigation.IsCheckedChanged += (_, _) => LineNumbers.IsEnabled = Navigation.IsChecked == true;
        ToolTip.SetTip(LineNumbers, "Source line labels accompany Go to editor navigation. The preference is retained when navigation is hidden.");
        SetValues(values);
    }

    public void SetValues(WorkbenchPreviewValues values)
    {
        Navigation.IsChecked  = values.ShowNavigation;
        LineNumbers.IsChecked = values.ShowLineNumbers;
        LineNumbers.IsEnabled = values.ShowNavigation;
        LineBreaks.IsChecked  = values.PreserveLineBreaks;
    }

    public WorkbenchPreviewValues Read()
    {
        return new(Navigation.IsChecked == true, LineNumbers.IsChecked == true, LineBreaks.IsChecked == true);
    }
}
