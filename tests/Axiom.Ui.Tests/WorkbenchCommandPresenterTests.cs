using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchCommandPresenterTests
{
    [AvaloniaFact]
    public void AllControlSurfacesRecheckAuthorityAndRestoreTheirOriginalHints()
    {
        var allowed = true;
        var calls = 0;
        var commands = new WorkbenchCommandRegistry([]);
        commands.Register(new WorkbenchCommand("save", "Save", () =>
        {
            calls++;
            return Task.CompletedTask;
        }, () => new(allowed, allowed ? null : "Resolve the conflict first.")));
        var presenter = new WorkbenchCommandPresenter(commands);
        var menu = presenter.CreateMenuItem("save")!;
        var button = new Button();
        ToolTip.SetTip(button, "Save current buffer");
        presenter.Bind(button, "save");
        presenter.Bind(button, "save");
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        menu.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Assert.Equal(2, calls);
        allowed = false;
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.Equal(2, calls);
        presenter.Refresh();
        Assert.False(menu.IsEnabled);
        Assert.False(button.IsEnabled);
        Assert.Equal("Resolve the conflict first.", AutomationProperties.GetHelpText(menu));
        Assert.Equal("Resolve the conflict first.", ToolTip.GetTip(button));
        allowed = true;
        presenter.Refresh();
        Assert.Equal("Save current buffer", ToolTip.GetTip(button));
        Assert.True(menu.IsEnabled);
        Assert.Null(presenter.CreateMenuItem("absent-capability"));
    }

    [AvaloniaFact]
    public void AttachedContributionsInNestedFlyoutsBindOnceAndKeepHostLabels()
    {
        var calls = 0;
        var commands = new WorkbenchCommandRegistry([]);
        commands.Register(new WorkbenchCommand("action", "Fallback title", () =>
        {
            calls++;
            return Task.CompletedTask;
        }, () => WorkbenchCommandAvailability.Available));
        var nested = new MenuItem { Header = "Host label", Tag = "retained target" };
        WorkbenchCommandPresenter.SetCommandId(nested, "action");
        var group = new MenuItem { Header = "Group" };
        group.Items.Add(nested);
        var flyout = new MenuFlyout();
        flyout.Items.Add(group);
        var button = new Button { Flyout = flyout };
        var presenter = new WorkbenchCommandPresenter(commands);
        presenter.BindTree(button);
        presenter.BindTree(button);
        nested.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Assert.Equal(1, calls);
        Assert.Equal("Host label", nested.Header);
        Assert.Equal("retained target", nested.Tag);
    }

    [AvaloniaFact]
    public void EffectiveShortcutChangesRefreshMenuGesturesAndToolbarHintsWithoutOldBindings()
    {
        string? shortcut = "Ctrl+N";
        var commands = new WorkbenchCommandRegistry([]);
        commands.Register(new WorkbenchCommand("new", "New document", () => Task.CompletedTask
                                            , () => WorkbenchCommandAvailability.Available
                                            , Shortcut: () => shortcut));
        var presenter = new WorkbenchCommandPresenter(commands);
        var menu = presenter.CreateMenuItem("new")!;
        var button = new Button();
        ToolTip.SetTip(button, "New unsaved document");
        presenter.Bind(button, "new");
        shortcut = "Ctrl+J";
        presenter.Refresh();
        Assert.True(menu.InputGesture!.Matches(Event(Key.J, KeyModifiers.Control)));
        Assert.Equal("New unsaved document — Ctrl+J", ToolTip.GetTip(button));
        Assert.DoesNotContain("Ctrl+N", ToolTip.GetTip(button)!.ToString());
        shortcut = null;
        presenter.Refresh();
        Assert.Null(menu.InputGesture);
        Assert.Equal("New unsaved document", ToolTip.GetTip(button));
    }

    [AvaloniaFact]
    public void ShortcutMatchingHonorsExactModifiersDisabledOverridesAndDigitKeys()
    {
        var bindings = new Dictionary<string, string?>
                       {
                           ["save"] = "Ctrl+S"
                         , ["all"]  = "Ctrl+Shift+S"
                         , ["tab"]  = "Alt+1"
                         , ["off"]  = null
                       };
        Assert.Equal("save", WorkbenchShortcutRouter.Find(bindings, Event(Key.S, KeyModifiers.Control)));
        Assert.Equal("all", WorkbenchShortcutRouter.Find(bindings, Event(Key.S, KeyModifiers.Control | KeyModifiers.Shift)));
        Assert.Equal("tab", WorkbenchShortcutRouter.Find(bindings, Event(Key.D1, KeyModifiers.Alt)));
        Assert.Null(WorkbenchShortcutRouter.Find(bindings, Event(Key.S, KeyModifiers.Control | KeyModifiers.Alt)));
        Assert.Null(WorkbenchShortcutRouter.Find(bindings, Event(Key.S, KeyModifiers.Meta | KeyModifiers.Control)));
    }

    private static KeyEventArgs Event(Key key, KeyModifiers modifiers)
    {
        return new KeyEventArgs
               {
                   Key          = key
                 , KeyModifiers = modifiers
               };
    }
}
