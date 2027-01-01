using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchClipboardReviewTests
{
    [AvaloniaFact]
    public async Task RequiresExplicitChoiceAndShowsItsPreviewBeforeReturningTheSelectedFormat()
    {
        var owner = new Window();
        owner.Show();
        try
        {
            WorkbenchClipboardChoice[] choices = [new("text", "Text", "plain", "No conversion")
                                                , new("html", "Converted HTML", "**bold**", "Review formatting")];
            var dialog = new WorkbenchClipboardReviewWindow(choices);
            var result = dialog.ShowDialog<string?>(owner);
            Assert.Null(dialog.Choices.SelectedItem);
            Assert.False(dialog.InsertButton.IsEnabled);
            dialog.Choices.SelectedItem = choices[1];
            Assert.Equal("**bold**", dialog.Preview.Text);
            Assert.Equal("Review formatting", dialog.Explanation.Text);
            dialog.InsertButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal("html", await result);
            var canceled = new WorkbenchClipboardReviewWindow(choices);
            var canceledResult = canceled.ShowDialog<string?>(owner);
            canceled.CancelButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Null(await canceledResult);
        }
        finally
        {
            owner.Close();
        }
    }
}
