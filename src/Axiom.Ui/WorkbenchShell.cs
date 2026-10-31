using Avalonia.Controls;

namespace Axiom.Ui;

public sealed class WorkbenchShell : DockPanel
{
    public void Compose(IReadOnlyList<Control> topRegions, Control footer, Control sideCommands, Control body)
    {
        Children.Clear();
        foreach (var region in topRegions)
        {
            SetDock(region, Dock.Top);
            Children.Add(region);
        }
        SetDock(footer, Dock.Bottom);
        SetDock(sideCommands, Dock.Left);
        Children.Add(footer);
        Children.Add(sideCommands);
        Children.Add(body);
    }
}
