using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Layout;

namespace Axiom.Ui;

public sealed class WorkbenchTabStrip : ListBox
{
    protected override Type StyleKeyOverride => typeof(ListBox);

    public WorkbenchTabStrip()
    {
        Classes.Add("workbench-tabs");
        AutomationProperties.SetName(this, "Open document tabs");
        ScrollViewer.SetHorizontalScrollBarVisibility(this, ScrollBarVisibility.Auto);
        ScrollViewer.SetVerticalScrollBarVisibility(this, ScrollBarVisibility.Disabled);
        ScrollViewer.SetAllowAutoHide(this, false);
        ItemsPanel = new FuncTemplate<Panel?>(() => new StackPanel { Orientation = Orientation.Horizontal });
    }
}
