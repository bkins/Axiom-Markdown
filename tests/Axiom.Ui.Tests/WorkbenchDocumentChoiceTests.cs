using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchDocumentChoiceTests
{
    [AvaloniaFact]
    public async Task AmbiguousDocumentsRequireAnExplicitChoiceAndCancelReturnsNoTarget()
    {
        var root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "document-choices"));
        var paths = new[] { Path.Combine(root, "First.md"), Path.Combine(root, "Other", "First.md") };
        var owner = new Window();
        owner.Show();
        try
        {
            var dialog = new WorkbenchDocumentChoiceWindow(root, paths);
            var result = dialog.ShowDialog<string?>(owner);
            Assert.Null(dialog.Candidates.SelectedItem);
            Assert.False(dialog.OpenButton.IsEnabled);
            dialog.CancelButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Null(await result);
            var selected = new WorkbenchDocumentChoiceWindow(root, paths);
            var choice = selected.ShowDialog<string?>(owner);
            selected.Candidates.SelectedItem = paths[1];
            Assert.True(selected.OpenButton.IsEnabled);
            selected.OpenButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(paths[1], await choice);
        }
        finally
        {
            owner.Close();
        }
    }
}
