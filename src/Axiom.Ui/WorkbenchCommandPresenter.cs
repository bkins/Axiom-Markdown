using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.LogicalTree;

namespace Axiom.Ui;

public sealed class WorkbenchCommandPresenter : AvaloniaObject
{
    public static readonly AttachedProperty<string?> CommandIdProperty =
        AvaloniaProperty.RegisterAttached<WorkbenchCommandPresenter, Control, string?>("CommandId");

    private readonly IWorkbenchCommandSource                       _commands;
    private readonly Dictionary<Control, WorkbenchCommandBinding>  _bindings = [];

    public WorkbenchCommandPresenter(IWorkbenchCommandSource commands)
    {
        ArgumentNullException.ThrowIfNull(commands);
        _commands = commands;
    }

    public static string? GetCommandId(Control control) => control.GetValue(CommandIdProperty);
    public static void SetCommandId(Control control, string? value) => control.SetValue(CommandIdProperty, value);

    public MenuItem? CreateMenuItem(string commandId, string? title = null)
    {
        var item = new MenuItem
                   {
                       Header = title
                     , Tag    = commandId
                   };
        return Bind(item, commandId) ? item : null;
    }

    public bool Bind(Control control, string commandId)
    {
        if (_bindings.TryGetValue(control, out var existing))
        {
            if (existing.Command.Id != commandId)
            {
                throw new InvalidOperationException("A contributed control cannot bind to two commands.");
            }
            return true;
        }
        var command = _commands.Find(commandId);
        if (command is null)
        {
            control.IsVisible = false;
            return false;
        }
        switch (control)
        {
            case MenuItem item:
                item.Header ??= command.Title;
                item.Click += async (_, _) => await ExecuteAsync(commandId);
                break;
            case Button button:
                button.Click += async (_, _) => await ExecuteAsync(commandId);
                break;
            default:
                throw new ArgumentException("Command controls must be buttons or menu items.", nameof(control));
        }
        if (string.IsNullOrWhiteSpace(AutomationProperties.GetName(control)))
        {
            AutomationProperties.SetName(control, command.Title);
        }
        SetCommandId(control, commandId);
        var binding = new WorkbenchCommandBinding(control, command, ToolTip.GetTip(control));
        _bindings.Add(control, binding);
        Refresh(binding);
        return true;
    }

    public void BindTree(Control root)
    {
        foreach (var control in root.GetLogicalDescendants().OfType<Control>().Prepend(root).ToArray())
        {
            if (GetCommandId(control) is { } commandId)
            {
                Bind(control, commandId);
            }
            if (control is Button { Flyout: MenuFlyout flyout })
            {
                foreach (var item in flyout.Items.OfType<Control>())
                {
                    BindTree(item);
                }
            }
        }
    }

    public void Refresh()
    {
        foreach (var binding in _bindings.Values)
        {
            Refresh(binding);
        }
    }

    private async Task ExecuteAsync(string commandId)
    {
        await _commands.ExecuteAsync(commandId);
        Refresh();
    }

    private static void Refresh(WorkbenchCommandBinding binding)
    {
        var availability = binding.Command.Availability();
        var shortcut = binding.Command.Shortcut?.Invoke();
        if (binding.Control is MenuItem item && binding.Command.Shortcut is not null)
        {
            item.InputGesture = shortcut is null ? null : KeyGesture.Parse(shortcut);
        }
        binding.Control.IsEnabled = availability.Enabled;
        var availableTip = shortcut is null ? binding.AvailableTip : (binding.AvailableTip ?? binding.Command.Title) + " — " + shortcut;
        ToolTip.SetTip(binding.Control, availability.Enabled ? availableTip : availability.Reason);
        AutomationProperties.SetHelpText(binding.Control, availability.Reason);
    }
}
