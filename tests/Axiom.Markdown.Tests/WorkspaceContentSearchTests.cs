using Axiom.Core;
using Xunit;

namespace Axiom.Markdown.Tests;

public sealed class WorkspaceContentSearchTests
{
    [Fact]
    public async Task SavedLiteralMatchesRetainCaseInsensitiveExactSourceLocations()
    {
        var root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "MarkdownSearch-" + Guid.NewGuid().ToString("N")));
        var path = Path.Combine(root, "Nested", "Notes.md");
        var files = new SearchFileStoreFixture(new Dictionary<string, string> { [path] = "First line\r\nNeedle and needle again\nLast line" });
        var response = await new WorkspaceSearchService(files).SearchAsync(root, "NEEDLE");
        Assert.Equal(2, response.Results.Count);
        Assert.All(response.Results, result => Assert.Equal(Path.Combine("Nested", "Notes.md"), result.RelativePath));
        Assert.Equal(new[] { 2, 2 }, response.Results.Select(result => result.LineNumber));
        Assert.Equal(new[] { 1, 12 }, response.Results.Select(result => result.ColumnNumber));
        Assert.Equal(new[] { 12, 23 }, response.Results.Select(result => result.MatchOffset));
        Assert.Equal(new[] { "Needle", "needle" }, response.Results.Select(result => result.MatchedText));
    }

    [Fact]
    public async Task UnreadableFilesAreDisclosedAndEmptyQueriesDoNotRead()
    {
        var root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "MarkdownSearch-" + Guid.NewGuid().ToString("N")));
        var readable = Path.Combine(root, "Readable.md");
        var unreadable = Path.Combine(root, "Unreadable.md");
        var files = new SearchFileStoreFixture(new Dictionary<string, string> { [readable] = "find me", [unreadable] = "ignored" }, unreadable);
        var service = new WorkspaceSearchService(files);
        var response = await service.SearchAsync(root, "find");
        Assert.Single(response.Results);
        Assert.Equal(unreadable, Assert.Single(response.SkippedPaths));
        var reads = files.Reads;
        Assert.Empty((await service.SearchAsync(root, " ")).Results);
        Assert.Equal(reads, files.Reads);
    }

    [Fact]
    public async Task CancellationDuringReadStopsSearchWithoutWriting()
    {
        var root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "MarkdownSearch-" + Guid.NewGuid().ToString("N")));
        var files = new SearchFileStoreFixture(new Dictionary<string, string> { [Path.Combine(root, "Notes.md")] = "needle" })
                    {
                        BeforeRead = token => Task.Delay(Timeout.Infinite, token)
                    };
        using var cancellation = new CancellationTokenSource();
        var operation = new WorkspaceSearchService(files).SearchAsync(root, "needle", cancellation.Token);
        Assert.Equal(1, files.Reads);
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => operation);
    }
}
