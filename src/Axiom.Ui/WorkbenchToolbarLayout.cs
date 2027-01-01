using Avalonia;
using Avalonia.Controls;
using Avalonia.LogicalTree;

namespace Axiom.Ui;

public static class WorkbenchToolbarLayout
{
    public static void Apply(Panel                                top
                           , Panel                                side
                           , IReadOnlyDictionary<string, Control> controls
                           , IReadOnlyList<string>                selected
                           , WorkbenchToolbarPlacement            placement
                           , Func<string, bool>?                  contextVisible = null)
    {
        var knownSelection = selected.Where(controls.ContainsKey).ToArray();
        if (knownSelection.Distinct(StringComparer.Ordinal).Count() != knownSelection.Length)
        {
            throw new ArgumentException("Toolbar command IDs must be unique.", nameof(selected));
        }

        foreach (var control in controls.Values)
        {
            top.Children.Remove(control);
            side.Children.Remove(control);
        }

        var onSide = placement == WorkbenchToolbarPlacement.Side;
        var target = onSide ? side : top;
        var index = Math.Min(1, top.Children.Count);
        foreach (var commandId in knownSelection)
        {
            var control = controls[commandId];
            if (onSide)
            {
                target.Children.Add(control);
            }
            else
            {
                target.Children.Insert(index++, control);
            }
            foreach (var button in control.GetLogicalDescendants().OfType<Button>().Prepend(control as Button).OfType<Button>())
            {
                button.Width   = onSide ? 34 : double.NaN;
                button.Height  = 32;
                button.Padding = new Thickness(5);
                button.MinWidth = button.MinHeight = 30;
            }
        }
        ApplyVisibility(controls, knownSelection, contextVisible);
    }

    public static void ApplyVisibility(IReadOnlyDictionary<string, Control> controls
                                     , IReadOnlyList<string>                selected
                                     , Func<string, bool>?                  contextVisible = null)
    {
        var visibleIds = selected.ToHashSet(StringComparer.Ordinal);
        foreach (var (commandId, control) in controls)
        {
            control.IsVisible = visibleIds.Contains(commandId) && (contextVisible?.Invoke(commandId) ?? true);
        }
    }
}
