using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchUnicodeTests
{
    [AvaloniaFact]
    public async Task SearchAndKeyboardInsertReturnTheCompleteMultiCodepointGlyph()
    {
        var owner = new Window();
        owner.Show();
        try
        {
            var picker = new WorkbenchUnicodeWindow();
            var result = picker.ShowDialog<string?>(owner);
            picker.Search.Text = "WARNING";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(1, picker.Choices.ItemCount);
            Assert.True(picker.InsertButton.IsEnabled);
            picker.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
            Assert.Equal("⚠️", await result);
        }
        finally
        {
            owner.Close();
        }
    }

    [AvaloniaFact]
    public async Task NoResultsDisableInsertAndCancelReturnsNothing()
    {
        var owner = new Window();
        owner.Show();
        try
        {
            var picker = new WorkbenchUnicodeWindow();
            var result = picker.ShowDialog<string?>(owner);
            picker.Search.Text = "no-symbol-817263";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0, picker.Choices.ItemCount);
            Assert.False(picker.InsertButton.IsEnabled);
            picker.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
            Assert.False(result.IsCompleted);
            picker.GetLogicalDescendants().OfType<Button>().Single(button => Equals(button.Content, "Cancel"))
                  .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Null(await result);
        }
        finally
        {
            owner.Close();
        }
    }

    [AvaloniaFact]
    public async Task ArrowSelectionKeepsSearchFocusAndUsesTheContributedCatalog()
    {
        var owner = new Window();
        owner.Show();
        try
        {
            var picker = new WorkbenchUnicodeWindow(["α Alpha", "β Beta"]);
            var result = picker.ShowDialog<string?>(owner);
            picker.Search.Focus();
            picker.Search.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Down });
            Assert.Equal(1, picker.Choices.SelectedIndex);
            Assert.True(picker.Search.IsKeyboardFocusWithin);
            picker.InsertButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal("β", await result);
        }
        finally
        {
            owner.Close();
        }
    }
}
