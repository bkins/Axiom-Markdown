using Avalonia.Controls;
using Avalonia.Input.Platform;
using Axiom.Core;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private bool _selectingTab;

    private WorkbenchCommandAvailability TabMovementAvailability(int direction)
    {
        if (Current is { } tab && _items.IndexOf(tab) + direction >= 0 && _items.IndexOf(tab) + direction < _items.Count)
        {
            return WorkbenchCommandAvailability.Available;
        }
        return new(false, "The tab is already at this edge.");
    }

    private Task MoveCurrentTabAsync(int direction)
    {
        if (Current is { } tab) MoveTab(tab, _items.IndexOf(tab) + direction);
        return Task.CompletedTask;
    }

    private void MoveTab(EditorTab tab, int targetIndex)
    {
        var sourceIndex = _items.IndexOf(tab);
        if (sourceIndex < 0) return;
        var destination = Math.Clamp(targetIndex, 0, _items.Count - 1);
        if (sourceIndex == destination) return;
        var active = Current;
        _selectingTab = true;
        try
        {
            _items.Move(sourceIndex, destination);
            _tabs.SelectedItem = active;
        }
        finally
        {
            _selectingTab = false;
        }
        RememberTabOrder();
    }

    private ContextMenu BuildTabContextMenu(EditorTab tab)
    {
        var menu = BuildDocumentFileContextMenu(tab);
        if (menu.Items.Count > 0) menu.Items.Add(new Separator());
        WorkbenchCommandAvailability Availability()
        {
            var available = !_busy && !_closing && _items.Contains(tab);
            return new(available, available ? null : "This tab is unavailable or another operation is running.");
        }
        menu.Items.Add(ContextAction("document.close", "Close document", () => CloseTabAsync(tab), Availability));
        foreach (var (id, title, direction) in new[]
        {
            ("document.tabLeft", "Move tab left", -1)
          , ("document.tabRight", "Move tab right", 1)
        })
        {
            menu.Items.Add(ContextAction(id, title, () =>
            {
                MoveTab(tab, _items.IndexOf(tab) + direction);
                return Task.CompletedTask;
            }, () =>
            {
                var available = Availability();
                var index = _items.IndexOf(tab);
                return !available.Enabled || index + direction < 0 || index + direction >= _items.Count
                    ? new(false, available.Reason ?? "The tab is already at this edge.")
                    : available;
            }));
        }
        return menu;
    }
}
