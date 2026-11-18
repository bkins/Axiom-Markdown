using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchDocumentDetailsWindowTests
{
    [AvaloniaFact]
    public async Task ReadOnlyDetailsUseTheHostSuppliedAccessibleTitle()
    {
        var owner = new Window();
        owner.Show();
        try
        {
            var details = new WorkbenchDocumentDetailsWindow("Document details", "Path: note.md\nState: Unsaved changes");
            var content = Assert.IsType<Grid>(details.Content);
            var text = Assert.Single(content.Children.OfType<TextBox>());
            var close = Assert.Single(content.Children.OfType<Button>());

            Assert.Equal("Document details", details.Title);
            Assert.Equal("Path: note.md\nState: Unsaved changes", text.Text);
            Assert.True(text.IsReadOnly);
            Assert.True(text.AcceptsReturn);
            Assert.Equal(details.Title, AutomationProperties.GetName(text));
            Assert.Equal("Close " + details.Title, AutomationProperties.GetName(close));

            var result = details.ShowDialog(owner);
            close.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await result;
            Assert.False(details.IsVisible);
        }

        finally
        {
            owner.Close();
        }

        var diagnostics = new WorkbenchDocumentDetailsWindow("Axiom Markdown diagnostics", "Build: 0.2.2");
        var diagnosticsContent = Assert.IsType<Grid>(diagnostics.Content);
        var diagnosticsText = Assert.Single(diagnosticsContent.Children.OfType<TextBox>());
        var diagnosticsClose = Assert.Single(diagnosticsContent.Children.OfType<Button>());
        Assert.Equal("Axiom Markdown diagnostics", AutomationProperties.GetName(diagnosticsText));
        Assert.Equal("Close Axiom Markdown diagnostics", AutomationProperties.GetName(diagnosticsClose));
    }
}
