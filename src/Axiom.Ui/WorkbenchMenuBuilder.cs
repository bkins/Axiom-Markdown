using Avalonia.Automation;
using Avalonia.Controls;

namespace Axiom.Ui;

public sealed class WorkbenchMenuBuilder
{
    private readonly WorkbenchCommandRegistry                            _commands;
    private readonly List<(MenuItem Item, WorkbenchCommand Command)>      _items = [];

    public WorkbenchMenuBuilder(WorkbenchCommandRegistry commands)
    {
        ArgumentNullException.ThrowIfNull(commands);
        _commands = commands;
    }

    public bool AddAction(MenuItem group, string commandId)
    {
        var command = _commands.Find(commandId);
        if (command is null)
        {
            return false;
        }

        var item = new MenuItem
                   {
                       Header = command.Title
                     , Tag    = command.Id
                   };
        AutomationProperties.SetName(item, command.Title);
        item.Click += async (_, _) => await _commands.ExecuteAsync(command.Id);
        _items.Add((item, command));
        Refresh(item, command);
        group.Items.Add(item);
        return true;
    }

    public void Refresh()
    {
        foreach (var (item, command) in _items)
        {
            Refresh(item, command);
        }
    }

    private static void Refresh(MenuItem item, WorkbenchCommand command)
    {
        var availability = command.Availability();
        item.IsEnabled = availability.Enabled;
        ToolTip.SetTip(item, availability.Reason);
        AutomationProperties.SetHelpText(item, availability.Reason);
    }
}
