using Avalonia;
using Avalonia.Controls;
using Avalonia.LogicalTree;

namespace Axiom.Ui;

public static class WorkbenchDensity
{
    public static void Apply(Border               commandBar
                           , IEnumerable<Control> commandPanels
                           , ItemsControl         documentTabs
                           , bool                 compact)
    {
        ArgumentNullException.ThrowIfNull(commandBar);
        ArgumentNullException.ThrowIfNull(commandPanels);
        ArgumentNullException.ThrowIfNull(documentTabs);
        commandBar.Padding = compact ? new Thickness(4, 1) : new Thickness(6, 3);
        foreach (var button in commandPanels.SelectMany(panel => panel.GetLogicalDescendants().OfType<Button>()).Distinct())
        {
            button.Padding   = new Thickness(compact ? 3 : 5);
            button.MinWidth  = compact ? 28 : 30;
            button.MinHeight = compact ? 28 : 30;
        }
        documentTabs.FontSize = compact ? 12 : 14;
    }
}
