using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchSettingsTests
{
    private static readonly WorkbenchAppearanceValues Initial = new("System", "Quiet", 15, true, true);

    [AvaloniaFact]
    public async Task CancelDoesNotInvokeHostValidationOrApplyTemporaryAppearance()
    {
        var owner = new Window();
        owner.Show();
        try
        {
            var applied = false;
            var dialog = new WorkbenchSettingsWindow("Review settings", Initial)
                         {
                             ApplySelection = values =>
                                              {
                                                  applied = true;
                                                  return values;
                                              }
                         };
            var result = dialog.ShowDialog<WorkbenchAppearanceValues?>(owner);
            dialog.Fields.ThemeSelector.SelectedItem = "Dark";
            dialog.Fields.FontSize.Value = 19;
            Click(dialog, "Cancel");
            Assert.Null(await result);
            Assert.False(applied);
        }
        finally
        {
            owner.Close();
        }
    }

    [AvaloniaFact]
    public async Task ApplyReadsSharedFieldsAndReturnsTheHostsValidatedResult()
    {
        var owner = new Window();
        owner.Show();
        try
        {
            var dialog = new WorkbenchSettingsWindow("Review settings", Initial, 10, 32)
                         {
                             ApplySelection = values => (values, "host-specific value")
                         };
            var result = dialog.ShowDialog<(WorkbenchAppearanceValues Values, string Extra)?>(owner);
            dialog.Fields.ThemeSelector.SelectedItem = "Light";
            dialog.Fields.MenuStyle.SelectedItem = "Rounded";
            dialog.Fields.FontSize.Value = 17;
            dialog.Fields.WordWrap.IsChecked = false;
            Click(dialog, "Apply");
            var selected = await result;
            Assert.NotNull(selected);
            Assert.Equal(new WorkbenchAppearanceValues("Light", "Rounded", 17, false, true), selected.Value.Values);
            Assert.Equal("host-specific value", selected.Value.Extra);
        }
        finally
        {
            owner.Close();
        }
    }

    [AvaloniaFact]
    public async Task InvalidFieldsAndHostValidationKeepTheDialogOpenWithAnAccessibleReason()
    {
        var owner = new Window();
        owner.Show();
        try
        {
            var calls = 0;
            var dialog = new WorkbenchSettingsWindow("Review settings", Initial)
                         {
                             ApplySelection = _ =>
                                              {
                                                  calls++;
                                                  throw new ArgumentException("Host setting requires a valid value.");
                                              }
                         };
            var result = dialog.ShowDialog<object?>(owner);
            dialog.Fields.ThemeSelector.SelectedItem = null;
            Click(dialog, "Apply");
            Assert.True(dialog.IsVisible);
            Assert.Equal(0, calls);
            dialog.Fields.ThemeSelector.SelectedItem = "System";
            Click(dialog, "Apply");
            Assert.Equal(1, calls);
            var message = dialog.GetLogicalDescendants().OfType<TextBlock>().Single(control => AutomationProperties.GetName(control) == "Settings validation message");
            Assert.Equal("Host setting requires a valid value.", message.Text);
            Click(dialog, "Cancel");
            Assert.Null(await result);
        }
        finally
        {
            owner.Close();
        }
    }

    [AvaloniaFact]
    public async Task NestedToolbarApplyIsOnlyADraftUntilTheParentSettingsApply()
    {
        var owner = new Window();
        owner.Show();
        try
        {
            var initialToolbar = new WorkbenchToolbarSettings("save", WorkbenchToolbarPlacement.Top);
            var dialog = new WorkbenchSettingsWindow("Review settings", Initial);
            dialog.ConfigureToolbar([new("save", "Save", "Save")], "save", initialToolbar);
            var result = dialog.ShowDialog<object?>(owner);
            Click(dialog, "Customize toolbar visibility and order…");
            var toolbar = Assert.Single(dialog.OwnedWindows.OfType<WorkbenchToolbarWindow>());
            toolbar.Items[0].Visible = false;
            Click(toolbar, "Apply");
            await Task.Yield();
            Assert.Equal("", dialog.ToolbarSettings!.Commands);
            Assert.Equal("save", initialToolbar.Commands);
            Click(dialog, "Cancel");
            Assert.Null(await result);
        }
        finally
        {
            owner.Close();
        }
    }

    private static void Click(Window window, string label)
    {
        var button = window.GetLogicalDescendants().OfType<Button>().Single(candidate => Equals(candidate.Content, label));
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
}
