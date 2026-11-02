using System.Text;
using Axiom.Core;
using Axiom.Infrastructure;
using Xunit;

namespace Axiom.Markdown.Tests;

public sealed class MarkdownSavedClipboardTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "MarkdownClipboard-" + Guid.NewGuid().ToString("N"));
    private string Workspace => Path.Combine(_root, "workspace");
    private MarkdownSavedClipboard Service => new(Path.Combine(_root, "state"));

    public MarkdownSavedClipboardTests() => Directory.CreateDirectory(Workspace);

    [Fact]
    public async Task SnapshotRetainsSavedBytesAfterSourceChangesAndOriginalIsNeverWritten()
    {
        var source = Path.Combine(Workspace, "source.md");
        await File.WriteAllBytesAsync(source, [239, 187, 191, 35, 32, 65, 13, 10]);
        var snapshot = await Service.CaptureAsync(Workspace, "source.md");
        await File.WriteAllTextAsync(source, "changed source");
        await Service.PasteAsync(Workspace, "copied.md", snapshot);
        Assert.Equal(new byte[] { 239, 187, 191, 35, 32, 65, 13, 10 }, await File.ReadAllBytesAsync(Path.Combine(Workspace, "copied.md")));
        Assert.Equal("changed source", await File.ReadAllTextAsync(source));
    }

    [Fact]
    public async Task EachPasteGetsFreshIdentityWhileBomLineEndingsAttachmentsAndEmptyFoldersRemain()
    {
        var source = Path.Combine(Workspace, "source");
        Directory.CreateDirectory(Path.Combine(source, "empty"));
        var identity = Guid.NewGuid();
        var text = "\uFEFF<!-- axiom:documentId=" + identity + " -->\r\n# Heading\r\n[asset](asset.bin)\r\n";
        await File.WriteAllBytesAsync(Path.Combine(source, "note.md"), Encoding.UTF8.GetBytes(text));
        await File.WriteAllBytesAsync(Path.Combine(source, "asset.bin"), [255, 0, 42]);
        var snapshot = await Service.CaptureAsync(Workspace, "source");
        Directory.Delete(source, recursive: true);
        await Service.PasteAsync(Workspace, "copy one", snapshot);
        await Service.PasteAsync(Workspace, "copy two", snapshot);
        var first = Encoding.UTF8.GetString(await File.ReadAllBytesAsync(Path.Combine(Workspace, "copy one", "note.md")));
        var second = Encoding.UTF8.GetString(await File.ReadAllBytesAsync(Path.Combine(Workspace, "copy two", "note.md")));
        Assert.NotEqual(identity, DocumentIdCodec.Find(first));
        Assert.NotEqual(DocumentIdCodec.Find(first), DocumentIdCodec.Find(second));
        Assert.Equal(text, DocumentIdCodec.Reassign(first, identity));
        Assert.Equal(new byte[] { 255, 0, 42 }, await File.ReadAllBytesAsync(Path.Combine(Workspace, "copy one", "asset.bin")));
        Assert.True(Directory.Exists(Path.Combine(Workspace, "copy one", "empty")));
    }

    [Fact]
    public async Task CollisionAndCancellationPreserveExistingTargetsWithoutStagingResidue()
    {
        await File.WriteAllTextAsync(Path.Combine(Workspace, "source.md"), "source");
        var snapshot = await Service.CaptureAsync(Workspace, "source.md");
        await File.WriteAllTextAsync(Path.Combine(Workspace, "existing.md"), "retained");
        await Assert.ThrowsAsync<IOException>(() => Service.PasteAsync(Workspace, "existing.md", snapshot));
        using var canceled = new CancellationTokenSource();
        canceled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Service.PasteAsync(Workspace, "canceled.md", snapshot, canceled.Token));
        Assert.Equal("retained", await File.ReadAllTextAsync(Path.Combine(Workspace, "existing.md")));
        Assert.False(File.Exists(Path.Combine(Workspace, "canceled.md")));
        Assert.Empty(Directory.GetFileSystemEntries(Workspace, ".axiom-copy-*"));
    }

    [Fact]
    public async Task InvalidUtf8MarkdownIsRefusedWithoutReplacingItsBytes()
    {
        var path = Path.Combine(Workspace, "invalid.md");
        await File.WriteAllBytesAsync(path, [255, 254, 42]);
        await Assert.ThrowsAsync<IOException>(() => Service.CaptureAsync(Workspace, "invalid.md"));
        Assert.Equal(new byte[] { 255, 254, 42 }, await File.ReadAllBytesAsync(path));
    }

    [Fact]
    public async Task ApplicationStateAndVersionControlContentsCannotEnterASnapshot()
    {
        Directory.CreateDirectory(Path.Combine(Workspace, "state"));
        await File.WriteAllTextAsync(Path.Combine(Workspace, "state", "private.md"), "private");
        var service = new MarkdownSavedClipboard(Path.Combine(Workspace, "state"));
        await Assert.ThrowsAsync<IOException>(() => service.CaptureAsync(Workspace, "state"));
        Directory.CreateDirectory(Path.Combine(Workspace, "folder", ".git"));
        await Assert.ThrowsAsync<IOException>(() => Service.CaptureAsync(Workspace, "folder"));
    }

    [Fact]
    public async Task OversizedSavedFileIsRefusedBeforeAllocatingItsContent()
    {
        var path = Path.Combine(Workspace, "large.md");
        await using (var stream = File.Create(path)) stream.SetLength(64L * 1024 * 1024 + 1);
        await Assert.ThrowsAsync<IOException>(() => Service.CaptureAsync(Workspace, "large.md"));
        Assert.Equal(64L * 1024 * 1024 + 1, new FileInfo(path).Length);
    }

    [Fact]
    public async Task EscapingAndStateDestinationsAreRejectedBeforeCreatingAnything()
    {
        await File.WriteAllTextAsync(Path.Combine(Workspace, "source.md"), "saved");
        var snapshot = await Service.CaptureAsync(Workspace, "source.md");
        await Assert.ThrowsAsync<IOException>(() => Service.PasteAsync(Workspace, "../outside.md", snapshot));
        var service = new MarkdownSavedClipboard(Path.Combine(Workspace, "state"));
        Directory.CreateDirectory(Path.Combine(Workspace, "state"));
        await Assert.ThrowsAsync<IOException>(() => service.PasteAsync(Workspace, "state/copy.md", snapshot));
        Assert.False(File.Exists(Path.Combine(_root, "outside.md")));
        Assert.Empty(Directory.GetFiles(Path.Combine(Workspace, "state")));
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);
}
