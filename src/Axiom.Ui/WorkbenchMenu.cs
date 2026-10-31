using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;

namespace Axiom.Ui;

public static class WorkbenchMenu
{
    public static MenuFlyout Compose(IEnumerable<MenuItem> groups)
    {
        var flyout = new MenuFlyout();
        foreach (var group in groups)
        {
            if (group.Items.Count > 0)
            {
                flyout.Items.Add(group);
            }
        }

        return flyout;
    }

    public static void Open(Button button, string? section = null)
    {
        button.Focus(NavigationMethod.Tab);
        button.Flyout?.ShowAt(button);
        if (section is null || button.Flyout is not MenuFlyout flyout)
        {
            return;
        }

        Dispatcher.UIThread.Post(() =>
        {
            var group = flyout.Items.OfType<MenuItem>()
                              .FirstOrDefault(candidate => candidate.Header?.ToString()?.Replace("_", "") == section);
            if (group is not null && group.IsEnabled)
            {
                group.Focus(NavigationMethod.Tab);
                group.IsSubMenuOpen = true;
            }
        }, DispatcherPriority.Loaded);
    }
}
