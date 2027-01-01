using Axiom.Infrastructure;
using Xunit;

namespace Axiom.Markdown.Tests;

public sealed class ExternalFileMonitorTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath()
                                               , "AxiomMarkdownMonitor"
                                               , Guid.NewGuid().ToString("N"));

    public ExternalFileMonitorTests() => Directory.CreateDirectory(_root);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public async Task AtomicSaveIsReportedAsAChangeInsteadOfAUserRename()
    {
        var path = Path.Combine(_root, "Note.md");
        await File.WriteAllTextAsync(path, "before");
        var changed = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var renamed = new TaskCompletionSource<(string OldPath, string NewPath)>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var monitor = new ExternalFileMonitor();
        monitor.Changed += (_, changedPath) => changed.TrySetResult(changedPath);
        monitor.Renamed += (_, paths) => renamed.TrySetResult(paths);
        monitor.Watch(path);

        await new FileDocumentStore().WriteAsync(path, "after");
        await Task.WhenAny(changed.Task, renamed.Task).WaitAsync(TimeSpan.FromSeconds(3));
        await Task.Delay(350);

        Assert.True(changed.Task.IsCompleted);
        Assert.Equal(Path.GetFullPath(path), await changed.Task);
        Assert.False(renamed.Task.IsCompleted);
        Assert.Equal("after", await File.ReadAllTextAsync(path));
    }

    [Fact]
    public async Task ActualDocumentMoveIsStillReportedAsARename()
    {
        var path = Path.Combine(_root, "Note.md");
        var movedPath = Path.Combine(_root, "Moved.md");
        await File.WriteAllTextAsync(path, "source");
        var changed = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var renamed = new TaskCompletionSource<(string OldPath, string NewPath)>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var monitor = new ExternalFileMonitor();
        monitor.Changed += (_, changedPath) => changed.TrySetResult(changedPath);
        monitor.Renamed += (_, paths) => renamed.TrySetResult(paths);
        monitor.Watch(path);

        File.Move(path, movedPath);
        await Task.WhenAny(changed.Task, renamed.Task).WaitAsync(TimeSpan.FromSeconds(3));

        Assert.True(renamed.Task.IsCompleted);
        Assert.False(changed.Task.IsCompleted);
        Assert.Equal((Path.GetFullPath(path), Path.GetFullPath(movedPath)), await renamed.Task);
    }
}
