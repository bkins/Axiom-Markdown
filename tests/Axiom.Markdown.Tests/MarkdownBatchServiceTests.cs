using Axiom.Core;
using Axiom.Infrastructure;
using Xunit;

namespace Axiom.Markdown.Tests;

public sealed class MarkdownBatchServiceTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "MarkdownBatch-" + Guid.NewGuid().ToString("N"));
    private string Workspace => Path.Combine(_root, "workspace");
    private MarkdownBatchService Service => new(Path.Combine(_root, "state"));
    private static IReadOnlyList<MarkdownBatchTarget> TwoFiles => [new("A.md", true), new("B.md", true)];

    public MarkdownBatchServiceTests()
    {
        Directory.CreateDirectory(Path.Combine(Workspace, "Target"));
        Directory.CreateDirectory(Path.Combine(Workspace, "Folder"));
        File.WriteAllText(Path.Combine(Workspace, "A.md"), "# A\n");
        File.WriteAllText(Path.Combine(Workspace, "B.md"), "# B\n");
        File.WriteAllText(Path.Combine(Workspace, "Folder", "Child.md"), "# Child\n");
        File.WriteAllBytes(Path.Combine(Workspace, "Folder", "asset.bin"), [1, 2, 3]);
    }

    [Fact]
    public async Task ChangedLaterSourceStopsTheEntireReviewedBatchBeforeTheFirstMove()
    {
        var plan = await Service.ReviewAsync(Workspace, MarkdownBatchOperation.Move, TwoFiles, "Target");
        await File.WriteAllTextAsync(Path.Combine(Workspace, "B.md"), "changed later source");
        var result = await Service.ApplyMutationAsync(plan, _ => Task.CompletedTask);
        Assert.False(result.Succeeded);
        Assert.Empty(result.Completed);
        Assert.True(File.Exists(Path.Combine(Workspace, "A.md")));
        Assert.False(File.Exists(Path.Combine(Workspace, "Target", "A.md")));
        Assert.Equal("changed later source", await File.ReadAllTextAsync(Path.Combine(Workspace, "B.md")));
    }

    [Fact]
    public async Task LateCollisionOnTheLastItemPreventsTheFirstMove()
    {
        var plan = await Service.ReviewAsync(Workspace, MarkdownBatchOperation.Move, TwoFiles, "Target");
        await File.WriteAllTextAsync(Path.Combine(Workspace, "Target", "B.md"), "external destination");
        var result = await Service.ApplyMutationAsync(plan, _ => Task.CompletedTask);
        Assert.Empty(result.Completed);
        Assert.False(result.Succeeded);
        Assert.True(File.Exists(Path.Combine(Workspace, "A.md")));
        Assert.False(File.Exists(Path.Combine(Workspace, "Target", "A.md")));
        Assert.Equal("external destination", await File.ReadAllTextAsync(Path.Combine(Workspace, "Target", "B.md")));
    }

    [Fact]
    public async Task FolderAndSelectedDescendantBecomeOneMoveAndRetainAttachmentBytes()
    {
        var targets = new[] { new MarkdownBatchTarget("A.md", true), new("Folder", false), new("Folder/Child.md", true) };
        var plan = await Service.ReviewAsync(Workspace, MarkdownBatchOperation.Move, targets, "Target");
        Assert.Equal(2, plan.Items.Count);
        var result = await Service.ApplyMutationAsync(plan, _ => Task.CompletedTask);
        Assert.True(result.Succeeded);
        Assert.Equal(2, result.Completed.Count);
        Assert.False(Directory.Exists(Path.Combine(Workspace, "Folder")));
        Assert.Equal("# Child\n", await File.ReadAllTextAsync(Path.Combine(Workspace, "Target", "Folder", "Child.md")));
        Assert.Equal(new byte[] { 1, 2, 3 }, await File.ReadAllBytesAsync(Path.Combine(Workspace, "Target", "Folder", "asset.bin")));
    }

    [Fact]
    public async Task FolderContentChangedAfterReviewPreventsEveryMove()
    {
        var plan = await Service.ReviewAsync(Workspace, MarkdownBatchOperation.Move, [new("A.md", true), new("Folder", false)], "Target");
        await File.WriteAllBytesAsync(Path.Combine(Workspace, "Folder", "asset.bin"), [9, 8, 7]);
        var result = await Service.ApplyMutationAsync(plan, _ => Task.CompletedTask);
        Assert.Empty(result.Completed);
        Assert.False(result.Succeeded);
        Assert.True(File.Exists(Path.Combine(Workspace, "A.md")));
        Assert.True(Directory.Exists(Path.Combine(Workspace, "Folder")));
        Assert.Empty(Directory.GetFileSystemEntries(Path.Combine(Workspace, "Target")));
    }

    [Fact]
    public async Task CancellationBeforeCommitLeavesAllSourcesInPlace()
    {
        var plan = await Service.ReviewAsync(Workspace, MarkdownBatchOperation.Move, TwoFiles, "Target");
        var result = await Service.ApplyMutationAsync(plan, _ => Task.CompletedTask, new CancellationToken(true));
        Assert.True(result.Canceled);
        Assert.Empty(result.Completed);
        Assert.True(File.Exists(Path.Combine(Workspace, "A.md")) && File.Exists(Path.Combine(Workspace, "B.md")));
    }

    [Fact]
    public async Task CancellationAfterOneCommitReportsItAndRetainsThePendingSource()
    {
        using var cancellation = new CancellationTokenSource();
        var plan = await Service.ReviewAsync(Workspace, MarkdownBatchOperation.Move, TwoFiles, "Target");
        var result = await Service.ApplyMutationAsync(plan, _ =>
        {
            cancellation.Cancel();
            return Task.CompletedTask;
        }, cancellation.Token);
        Assert.True(result.Canceled);
        Assert.Equal("A.md", Assert.Single(result.Completed).SourceRelative);
        Assert.True(File.Exists(Path.Combine(Workspace, "Target", "A.md")));
        Assert.True(File.Exists(Path.Combine(Workspace, "B.md")));
        Assert.False(File.Exists(Path.Combine(Workspace, "Target", "B.md")));
    }

    [Fact]
    public async Task MetadataFailureAfterACommitKeepsItsCompletedIdentityAndStops()
    {
        var plan = await Service.ReviewAsync(Workspace, MarkdownBatchOperation.Move, TwoFiles, "Target");
        var result = await Service.ApplyMutationAsync(plan, _ => throw new InvalidOperationException("metadata update failed"));
        Assert.Equal("A.md", Assert.Single(result.Completed).SourceRelative);
        Assert.Contains("metadata update failed", result.Error);
        Assert.True(File.Exists(Path.Combine(Workspace, "Target", "A.md")));
        Assert.True(File.Exists(Path.Combine(Workspace, "B.md")));
    }

    [Fact]
    public async Task CollisionIntroducedBetweenCommitsNeverOverwritesTheNewDestination()
    {
        var plan = await Service.ReviewAsync(Workspace, MarkdownBatchOperation.Move, TwoFiles, "Target");
        var result = await Service.ApplyMutationAsync(plan, _ => File.WriteAllTextAsync(Path.Combine(Workspace, "Target", "B.md"), "new destination"));
        Assert.Single(result.Completed);
        Assert.False(result.Succeeded);
        Assert.True(File.Exists(Path.Combine(Workspace, "B.md")));
        Assert.Equal("new destination", await File.ReadAllTextAsync(Path.Combine(Workspace, "Target", "B.md")));
    }

    [Theory]
    [InlineData("Folder/state")]
    [InlineData("Target")]
    public async Task StateSourcesOrDestinationsAbortPreflightWithoutMutation(string stateRelative)
    {
        var service = new MarkdownBatchService(Path.Combine(Workspace, stateRelative));
        await Assert.ThrowsAsync<IOException>(() => service.ReviewAsync(Workspace, MarkdownBatchOperation.Move, [new("A.md", true), new("Folder", false)], "Target"));
        Assert.True(File.Exists(Path.Combine(Workspace, "A.md")));
        Assert.True(Directory.Exists(Path.Combine(Workspace, "Folder")));
        Assert.Empty(Directory.GetFileSystemEntries(Path.Combine(Workspace, "Target")));
    }

    [Fact]
    public async Task DescendantDestinationAndDuplicateDestinationNamesAreRejected()
    {
        Directory.CreateDirectory(Path.Combine(Workspace, "Folder", "Sub"));
        await Assert.ThrowsAsync<IOException>(() => Service.ReviewAsync(Workspace, MarkdownBatchOperation.Move, [new("A.md", true), new("Folder", false)], "Folder/Sub"));
        await File.WriteAllTextAsync(Path.Combine(Workspace, "Folder", "A.md"), "second A");
        await Assert.ThrowsAsync<IOException>(() => Service.ReviewAsync(Workspace, MarkdownBatchOperation.Move, [new("A.md", true), new("Folder/A.md", true)], "Target"));
        Assert.True(File.Exists(Path.Combine(Workspace, "A.md")));
        Assert.Equal("second A", await File.ReadAllTextAsync(Path.Combine(Workspace, "Folder", "A.md")));
    }

    [Fact]
    public async Task OpenPlanDeduplicatesSelectedDescendantsAndIncludesOnlyMarkdown()
    {
        var plan = await Service.ReviewAsync(Workspace, MarkdownBatchOperation.Open, [new("Folder", false), new("Folder/Child.md", true), new("A.md", true)]);
        Assert.Equal(2, plan.Items.Count);
        Assert.Equal(2, plan.DocumentsToOpen.Count);
        Assert.All(plan.DocumentsToOpen, path => Assert.EndsWith(".md", path));
        Assert.False(Directory.Exists(Path.Combine(_root, "state")));
        Assert.True(File.Exists(Path.Combine(Workspace, "A.md")));
    }

    [Fact]
    public async Task NonMarkdownOrMissingLaterOpenTargetCannotProduceAnOpenPlan()
    {
        await Assert.ThrowsAsync<IOException>(() => Service.ReviewAsync(Workspace, MarkdownBatchOperation.Open, [new("A.md", true), new("Folder/asset.bin", true)]));
        await Assert.ThrowsAsync<IOException>(() => Service.ReviewAsync(Workspace, MarkdownBatchOperation.Open, [new("A.md", true), new("missing.md", true)]));
        Assert.True(File.Exists(Path.Combine(Workspace, "A.md")));
        Assert.False(Directory.Exists(Path.Combine(_root, "state")));
    }

    public void Dispose()
    {
        var fullRoot = Path.GetFullPath(_root);
        if (!fullRoot.StartsWith(Path.GetFullPath(Path.GetTempPath()), StringComparison.OrdinalIgnoreCase)
            || !Path.GetFileName(fullRoot).StartsWith("MarkdownBatch-", StringComparison.Ordinal)) throw new IOException("Refusing cleanup outside the owned batch fixture.");
        Directory.Delete(fullRoot, recursive: true);
    }
}
