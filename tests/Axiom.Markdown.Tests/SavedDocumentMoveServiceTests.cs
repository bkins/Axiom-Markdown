using System.Text;
using Axiom.Infrastructure;
using Xunit;

namespace Axiom.Markdown.Tests;

public sealed class SavedDocumentMoveServiceTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "MarkdownReviewedMove-" + Guid.NewGuid().ToString("N"));
    private string Workspace => Path.Combine(_root, "workspace");
    private string Source => Path.Combine(_root, "outside", "Source.md");
    private SavedDocumentMoveService Service => new(Path.Combine(_root, "state"));

    public SavedDocumentMoveServiceTests()
    {
        Directory.CreateDirectory(Workspace);
        Directory.CreateDirectory(Path.GetDirectoryName(Source)!);
        File.WriteAllText(Source, "# Source\n");
    }

    [Fact]
    public async Task ReviewDoesNotMutateAndCommitPreservesOriginalBytes()
    {
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes("# Source\r\n\r\n[link](relative.md)\r\n")).ToArray();
        await File.WriteAllBytesAsync(Source, bytes);
        var plan = await Service.ReviewAsync(Workspace, Source, "Moved.md");
        Assert.Equal(bytes, await File.ReadAllBytesAsync(Source));
        Assert.False(File.Exists(plan.Destination));
        Assert.False(Directory.Exists(Path.Combine(_root, "state")));
        Assert.Equal(plan.Destination, await Service.ApplyAsync(plan));
        Assert.False(File.Exists(Source));
        Assert.Equal(bytes, await File.ReadAllBytesAsync(plan.Destination));
    }

    [Fact]
    public async Task SourceChangedAfterReviewIsRetainedAndNotMoved()
    {
        var plan = await Service.ReviewAsync(Workspace, Source, "Moved.md");
        await File.WriteAllTextAsync(Source, "changed after review");
        await Assert.ThrowsAsync<IOException>(() => Service.ApplyAsync(plan));
        Assert.Equal("changed after review", await File.ReadAllTextAsync(Source));
        Assert.False(File.Exists(plan.Destination));
    }

    [Fact]
    public async Task DestinationCreatedAfterReviewIsNeverOverwritten()
    {
        var plan = await Service.ReviewAsync(Workspace, Source, "Moved.md");
        await File.WriteAllTextAsync(plan.Destination, "keep destination");
        await Assert.ThrowsAsync<IOException>(() => Service.ApplyAsync(plan));
        Assert.Equal("keep destination", await File.ReadAllTextAsync(plan.Destination));
        Assert.Equal("# Source\n", await File.ReadAllTextAsync(Source));
    }

    [Fact]
    public async Task CancellationBeforeCommitLeavesBothPathsUntouched()
    {
        var plan = await Service.ReviewAsync(Workspace, Source, "Moved.md");
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Service.ApplyAsync(plan, new CancellationToken(true)));
        Assert.True(File.Exists(Source));
        Assert.False(File.Exists(plan.Destination));
    }

    [Theory]
    [InlineData("../escape.md")]
    [InlineData(".git/moved.md")]
    [InlineData(".hg/moved.md")]
    [InlineData("missing/moved.md")]
    public async Task InvalidDestinationCannotEscapeTheWorkspaceOrCreateParents(string relative)
    {
        await Assert.ThrowsAnyAsync<IOException>(() => Service.ReviewAsync(Workspace, Source, relative));
        Assert.True(File.Exists(Source));
        Assert.Empty(Directory.GetFileSystemEntries(Workspace));
        Assert.False(File.Exists(Path.Combine(_root, "escape.md")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ApplicationStateCannotBeAMoveSourceOrDestination(bool sourceInState)
    {
        var state = Path.Combine(Workspace, "state");
        Directory.CreateDirectory(state);
        var service = new SavedDocumentMoveService(state);
        var source = sourceInState ? Path.Combine(state, "Source.md") : Source;
        await File.WriteAllTextAsync(source, "keep state and source");
        await Assert.ThrowsAsync<IOException>(() => service.ReviewAsync(Workspace, source, sourceInState ? "Moved.md" : "state/Moved.md"));
        Assert.Equal("keep state and source", await File.ReadAllTextAsync(source));
        Assert.False(File.Exists(Path.Combine(state, "Moved.md")));
    }

    [Fact]
    public async Task VersionControlSourceIsRejectedWithoutMutation()
    {
        var metadata = Path.Combine(_root, ".git");
        Directory.CreateDirectory(metadata);
        var source = Path.Combine(metadata, "Source.md");
        await File.WriteAllTextAsync(source, "keep metadata");
        await Assert.ThrowsAsync<IOException>(() => Service.ReviewAsync(Workspace, source, "Moved.md"));
        Assert.Equal("keep metadata", await File.ReadAllTextAsync(source));
        Assert.Empty(Directory.GetFileSystemEntries(Workspace));
    }

    public void Dispose()
    {
        var expectedParent = Path.GetFullPath(Path.GetTempPath());
        var fullRoot = Path.GetFullPath(_root);
        if (!fullRoot.StartsWith(expectedParent, StringComparison.OrdinalIgnoreCase) || !Path.GetFileName(fullRoot).StartsWith("MarkdownReviewedMove-", StringComparison.Ordinal))
        {
            throw new IOException("Refusing cleanup outside the owned move fixture.");
        }
        Directory.Delete(fullRoot, recursive: true);
    }
}
