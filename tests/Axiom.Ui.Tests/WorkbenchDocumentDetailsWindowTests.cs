using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchDocumentDetailsWindowTests
{
    [AvaloniaFact]
    public async Task DetailsAreReadableAndCloseWithoutChangingHostState()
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
            Assert.Equal("Document details", AutomationProperties.GetName(text));
            Assert.Equal("Close document details", AutomationProperties.GetName(close));

            var result = details.ShowDialog(owner);
            close.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await result;
            Assert.False(details.IsVisible);
        }
        finally
        {
            owner.Close();
        }
    }
}
