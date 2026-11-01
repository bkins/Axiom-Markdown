using Avalonia.Controls;

namespace Axiom.Ui;

public static class WorkbenchPreviewScrollPresentation
{
    public static void Apply(Control control, bool enabled)
    {
        control.Opacity = enabled ? 1 : 0.7;
        ToolTip.SetTip(control, enabled
            ? "Scroll synchronization is on — click for independent scrolling"
            : "Scroll synchronization is off — click to synchronize editor and preview");
    }
}
