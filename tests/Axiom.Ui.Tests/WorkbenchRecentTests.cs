using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchRecentTests
{
    [AvaloniaFact]
    public async Task OpeningReturnsTheCapturedTypedValueAndCancelDoesNotTouchHistory()
    {
        var value = new object();
        var calls = 0;
        var owner = new Window();
        owner.Show();
        try
        {
            var entries = new[] { new WorkbenchRecentItem<object>("path", "file — path", value) };
            Task<IReadOnlyList<WorkbenchRecentItem<object>>> Forget(string? key)
            {
                calls++;
                return Task.FromResult<IReadOnlyList<WorkbenchRecentItem<object>>>([]);
            }
            var dialog = new WorkbenchRecentWindow<object>(entries, Forget);
            var result = dialog.ShowDialog<object?>(owner);
            Assert.DoesNotContain(dialog.GetLogicalDescendants().OfType<Button>(), button => Equals(button.Content, "Help"));
            Assert.False(Button(dialog, "Open").IsEnabled);
            dialog.Documents.SelectedIndex = 0;
            Button(dialog, "Open").RaiseEvent(new RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));
            Assert.Same(value, await result);
            var cancelled = new WorkbenchRecentWindow<object>(entries, Forget);
            var cancellation = cancelled.ShowDialog<object?>(owner);
            Button(cancelled, "Cancel").RaiseEvent(new RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));
            Assert.Null(await cancellation);
            Assert.Equal(0, calls);
        }
        finally
        {
            owner.Close();
        }
    }

    [AvaloniaFact]
    public void ForgetUsesOnlySelectedKeyAndClearSentinelAndReportsFailureWithoutClosing()
    {
        var keys = new List<string?>();
        var entries = new[] { new WorkbenchRecentItem<object>("captured", "Label", new object()) };
        var fail = false;
        var dialog = new WorkbenchRecentWindow<object>(entries, key =>
        {
            keys.Add(key);
            if (fail) throw new IOException("Locked history");
            return Task.FromResult<IReadOnlyList<WorkbenchRecentItem<object>>>(key is null ? [] : entries);
        });
        dialog.Show();
        try
        {
            dialog.Documents.SelectedIndex = 0;
            Button(dialog, "Remove selected").RaiseEvent(new RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));
            Assert.Equal("captured", Assert.Single(keys));
            fail = true;
            Button(dialog, "Clear history").RaiseEvent(new RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));
            Assert.Contains("Locked history", dialog.Message.Text);
            Assert.True(dialog.IsVisible);
            Assert.Equal(1, dialog.Documents.ItemCount);
            fail = false;
            Button(dialog, "Clear history").RaiseEvent(new RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));
            Assert.Null(keys[^1]);
            Assert.Equal(0, dialog.Documents.ItemCount);
            Assert.False(Button(dialog, "Open").IsEnabled);
        }
        finally
        {
            dialog.Close();
        }
    }

    private static Button Button(WorkbenchRecentWindow<object> window, string label)
    {
        return window.GetLogicalDescendants().OfType<Button>().Single(button => Equals(button.Content, label));
    }
}
