using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchImportWindowTests
{
    [AvaloniaFact]
    public void ReviewShowsWarningsAndTruncatesOnlyThePreview()
    {
        var markdown = new string('x', 160001);
        var window = new WorkbenchImportPreviewWindow("source.docx", markdown, ["Image omitted"]);
        Assert.True(window.Preview.IsReadOnly);
        Assert.Equal(160000, window.Preview.Text!.Length);
        Assert.Contains("Image omitted", window.Warnings.Text);
        Assert.Contains("full converted document", window.Warnings.Text);
        Assert.Equal(160001, markdown.Length);
    }

    [AvaloniaFact]
    public async Task CancelWaitsForTheOwnedConversionToObserveCancellation()
    {
        var owner = new Window();
        owner.Show();
        var canceled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<string> ConvertAsync(string path, CancellationToken cancellation)
        {
            try
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellation);
                return path;
            }
            catch (OperationCanceledException)
            {
                canceled.TrySetResult();
                throw;
            }
        }
        var operation = WorkbenchImportProgressWindow<string>.RunAsync(owner, "source.html", CancellationToken.None, ConvertAsync);
        var dialog = owner.OwnedWindows.OfType<WorkbenchImportProgressWindow<string>>().Single();
        dialog.GetLogicalDescendants().OfType<Button>().Single().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Assert.Null(await operation);
        Assert.True(canceled.Task.IsCompleted);
        owner.Close();
    }
}
