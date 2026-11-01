using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace Axiom.Ui;

public sealed class WorkbenchToolRail : Border
{
    private readonly StackPanel _actions = new() { Spacing = 6 };
    private readonly Dictionary<Button, WorkbenchToolAction> _bindings = [];
    public bool HasActions => _bindings.Count != 0;
    public IReadOnlyList<Button> Buttons => _bindings.Keys.ToArray();

    public WorkbenchToolRail()
    {
        Padding         = new Thickness(3, 8);
        BorderThickness = new Thickness(1, 0, 0, 0);
        IsVisible       = false;
        Child           = new ScrollViewer
        {
            Content                       = _actions
          , HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
          , VerticalScrollBarVisibility   = ScrollBarVisibility.Auto
        };
        AutomationProperties.SetName(this, "Workbench tools");
    }

    public void SetActions(IReadOnlyList<WorkbenchToolAction> actions)
    {
        ArgumentNullException.ThrowIfNull(actions);
        if (actions.Any(action => string.IsNullOrWhiteSpace(action.Id) || action.Activate is null || action.Availability is null)
            || actions.Select(action => action.Id).Distinct(StringComparer.Ordinal).Count() != actions.Count)
        {
            throw new ArgumentException("Tool actions require unique IDs, activation and availability.", nameof(actions));
        }
        _actions.Children.Clear();
        _bindings.Clear();
        foreach (var action in actions)
        {
            if (action.SeparatorBefore && _actions.Children.Count != 0) _actions.Children.Add(new Separator());
            var button = new Button
            {
                Tag       = action.Id
              , Content   = action.Glyph
              , MinWidth  = 30
              , MinHeight = 30
            };
            AutomationProperties.SetName(button, action.Title);
            button.Click += async (_, _) =>
            {
                if (_bindings.TryGetValue(button, out var registered) && ReferenceEquals(registered, action) && action.Availability().Enabled)
                {
                    await action.Activate();
                }
                Refresh();
            };
            _bindings.Add(button, action);
            _actions.Children.Add(button);
        }
        IsVisible = HasActions;
        Refresh();
    }

    public void Refresh()
    {
        foreach (var (button, action) in _bindings)
        {
            var availability = action.Availability();
            button.IsEnabled = availability.Enabled;
            ToolTip.SetTip(button, availability.Enabled ? action.Title : availability.Reason);
            AutomationProperties.SetHelpText(button, availability.Reason);
        }
    }
}
