using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;

namespace Axiom.Ui;

public sealed class WorkbenchActionRow : Border
{
    public Panel Actions => (Panel)Child!;

    public WorkbenchActionRow()
    {
        Padding         = new Thickness(6, 2);
        BorderThickness = new Thickness(0, 0, 0, 1);
        Child           = new WrapPanel();
        IsVisible       = false;
    }

    public void ApplyVisibility(bool expanded, bool suppressed = false)
    {
        IsVisible = expanded && !suppressed;
        Actions.IsVisible = expanded;
    }

    public static void ConfigureToggle(Button toggle, bool expanded)
    {
        var title = expanded ? "Hide file actions" : "Show file actions";
        toggle.Content = expanded ? "⌃" : "⌄";
        AutomationProperties.SetName(toggle, title);
        ToolTip.SetTip(toggle, title);
    }
}
