using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchExternalChangeWindowTests
{
    [AvaloniaFact]
    public async Task ComparisonShowsBothReadOnlyVersionsAndReturnsSelectedChoice()
    {
        var owner = new Window();
        owner.Show();
        try
        {
            var dialog = new WorkbenchExternalChangeWindow("Axiom Markdown", "local text", "disk text");
            var content = Assert.IsType<Grid>(dialog.Content);
            var versions = content.Children.OfType<TextBox>().ToArray();
            var choices = content.Children.OfType<StackPanel>().Single();
            var buttons = choices.Children.OfType<Button>().ToArray();

            Assert.Equal("Axiom Markdown", dialog.Title);
            Assert.Equal(new[] { "local text", "disk text" }, versions.Select(version => version.Text));
            Assert.All(versions, version => Assert.True(version.IsReadOnly));
            Assert.Equal(new[] { "Your version", "Saved version" }, versions.Select(AutomationProperties.GetName));
            Assert.Equal(new[] { "Use my edits", "Reload disk version", "Keep editing" }, buttons.Select(button => button.Content));
            Assert.All(buttons, button => Assert.Equal(button.Content, AutomationProperties.GetName(button)));

            var result = dialog.ShowDialog<WorkbenchExternalChangeChoice>(owner);
            buttons[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            Assert.Equal(WorkbenchExternalChangeChoice.ReloadFromDisk, await result);
        }
        finally
        {
            owner.Close();
        }
    }

    [AvaloniaFact]
    public async Task ClosingComparisonLeavesConflictUnresolved()
    {
        var owner = new Window();
        owner.Show();
        try
        {
            var dialog = new WorkbenchExternalChangeWindow("Axiom", "local", "disk");
            var result = dialog.ShowDialog<WorkbenchExternalChangeChoice>(owner);
            dialog.Close();

            Assert.Equal(WorkbenchExternalChangeChoice.KeepEditing, await result);
        }
        finally
        {
            owner.Close();
        }
    }
}
