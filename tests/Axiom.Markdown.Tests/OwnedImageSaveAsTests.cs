using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Axiom.Core;
using Axiom.Infrastructure;
using Xunit;

namespace Axiom.Markdown.Tests;

public sealed class OwnedImageSaveAsTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "AxiomOwnedImageSave-" + Guid.NewGuid().ToString("N"));
    private static byte[] ImageBytes => Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aBv8AAAAASUVORK5CYII=");
    private string FirstDocument => Path.Combine(_root, "first", "document.md");
    private string SecondDocument => Path.Combine(_root, "second", "document.md");

    [Fact]
    public async Task SaveAsCopiesItsOwnedImageToTheNewDocumentFolderWithoutChangingOriginals()
    {
        var state = new EditorStateStore(new AppDataPaths(Path.Combine(_root, "state")));
        await state.InitializeAsync();
        var service = new DocumentService(new FileDocumentStore(extractImportImages: true), state, state);
        var session = service.NewDocument();
        var hash = Convert.ToHexStringLower(SHA256.HashData(ImageBytes));
        session.UpdateText("# Images\n\n![image][axiom-import-image-" + hash + "]\n\n[axiom-import-image-" + hash
            + "]: data:image/png;base64," + Convert.ToBase64String(ImageBytes) + "\n");
        var first = Path.Combine(_root, "first", "document.md");
        await service.SaveAsAsync(session, first);
        var originalMarkdown = await File.ReadAllBytesAsync(first);
        var originalAsset = ReferencedImagePath(session.Text, first);
        Assert.True(File.Exists(originalAsset));
        var second = Path.Combine(_root, "second", "document.md");
        await service.SaveAsAsync(session, second);
        var copiedAsset = ReferencedImagePath(session.Text, second);
        Assert.True(File.Exists(copiedAsset), "Save As left the owned image reference pointing at a missing destination asset.");
        Assert.NotEqual(originalAsset, copiedAsset);
        Assert.Equal(ImageBytes, await File.ReadAllBytesAsync(copiedAsset));
        Assert.Equal(ImageBytes, await File.ReadAllBytesAsync(originalAsset));
        Assert.Equal(originalMarkdown, await File.ReadAllBytesAsync(first));
        Assert.False(session.IsDirty);
    }

    [Theory]
    [InlineData("../outside.png")]
    [InlineData("https://example.invalid/image.png")]
    [InlineData("C:/outside.png")]
    public async Task ChangedOwnedDestinationsCannotReadOutsideTheCanonicalAssetFolder(string relative)
    {
        var (service, session) = await SavedSessionAsync();
        var original = await File.ReadAllBytesAsync(FirstDocument);
        var changed = Regex.Replace(session.Text, @"(?m)(^\[axiom-import-image-[0-9a-f]{64}\]: )[^\r\n]+", match => match.Groups[1].Value + relative);
        session.UpdateText(changed);
        Directory.CreateDirectory(Path.GetDirectoryName(SecondDocument)!);
        await File.WriteAllTextAsync(SecondDocument, "retained destination");
        await Assert.ThrowsAsync<IOException>(() => service.SaveAsAsync(session, SecondDocument));
        Assert.Equal("retained destination", await File.ReadAllTextAsync(SecondDocument));
        Assert.Equal(original, await File.ReadAllBytesAsync(FirstDocument));
        Assert.Equal(changed, session.Text);
        Assert.Equal(FirstDocument, session.Path);
        Assert.True(session.IsDirty);
        Assert.Empty(Directory.GetDirectories(Path.GetDirectoryName(SecondDocument)!, "imported-assets-*"));
    }

    [Fact]
    public async Task ChangedAssetHashDoesNotReplaceTheDestinationOrLoseTheWorkingDraft()
    {
        var (service, session) = await SavedSessionAsync();
        var asset = ReferencedImagePath(session.Text, FirstDocument);
        var editedAsset = ImageBytes.Append((byte)42).ToArray();
        await File.WriteAllBytesAsync(asset, editedAsset);
        session.UpdateText(session.Text + "\nunsaved working text\n");
        var changed = session.Text;
        Directory.CreateDirectory(Path.GetDirectoryName(SecondDocument)!);
        await File.WriteAllTextAsync(SecondDocument, "retained destination");
        await Assert.ThrowsAsync<IOException>(() => service.SaveAsAsync(session, SecondDocument));
        Assert.Equal("retained destination", await File.ReadAllTextAsync(SecondDocument));
        Assert.Equal(editedAsset, await File.ReadAllBytesAsync(asset));
        Assert.Equal(changed, session.Text);
        Assert.True(session.IsDirty);
        Assert.Equal(FirstDocument, session.Path);
        Assert.Empty(Directory.GetDirectories(Path.GetDirectoryName(SecondDocument)!, "imported-assets-*"));
    }

    [Fact]
    public async Task CanceledSaveAsLeavesTheDraftDestinationAndOwnedAssetsInPlace()
    {
        var (service, session) = await SavedSessionAsync();
        var asset = ReferencedImagePath(session.Text, FirstDocument);
        session.UpdateText(session.Text + "\nunsaved working text\n");
        var changed = session.Text;
        Directory.CreateDirectory(Path.GetDirectoryName(SecondDocument)!);
        await File.WriteAllTextAsync(SecondDocument, "retained destination");
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.SaveAsAsync(session, SecondDocument, cancellation.Token));
        Assert.Equal(changed, session.Text);
        Assert.True(session.IsDirty);
        Assert.Equal(FirstDocument, session.Path);
        Assert.Equal(ImageBytes, await File.ReadAllBytesAsync(asset));
        Assert.Equal("retained destination", await File.ReadAllTextAsync(SecondDocument));
        Assert.Empty(Directory.GetDirectories(Path.GetDirectoryName(SecondDocument)!, "imported-assets-*"));
        Assert.Empty(Directory.GetFiles(Path.GetDirectoryName(SecondDocument)!, "*.tmp"));
    }

    [Fact]
    public async Task SaveAsWithinTheSameFolderReusesTheExistingOwnedAsset()
    {
        var (service, session) = await SavedSessionAsync();
        var asset = ReferencedImagePath(session.Text, FirstDocument);
        var destination = Path.Combine(Path.GetDirectoryName(FirstDocument)!, "renamed.md");
        await service.SaveAsAsync(session, destination);
        Assert.Equal(asset, ReferencedImagePath(session.Text, destination));
        Assert.Single(Directory.GetDirectories(Path.GetDirectoryName(FirstDocument)!, "imported-assets-*"));
        Assert.Equal(ImageBytes, await File.ReadAllBytesAsync(asset));
    }

    [Fact]
    public async Task OrdinaryImageLinksAndFencedMarkerExamplesAreNotRewrittenOrRead()
    {
        var (service, session) = await SavedSessionAsync();
        const string text = "# Handwritten\r\n\r\n![ordinary](images/not-present.png)\r\n\r\n```markdown\r\n[axiom-import-image-aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa]: ../not-read.png\r\n```\r\n";
        session.UpdateText(text);
        await service.SaveAsAsync(session, SecondDocument);
        Assert.Equal(text, session.Text);
        Assert.Equal(text, await File.ReadAllTextAsync(SecondDocument));
        Assert.Empty(Directory.GetDirectories(Path.GetDirectoryName(SecondDocument)!, "imported-assets-*"));
    }

    [Fact]
    public async Task RepeatedImageUsesShareOneCopiedAssetAndKeepCrLfSource()
    {
        var (service, session) = await SavedSessionAsync();
        var hash = Convert.ToHexStringLower(SHA256.HashData(ImageBytes));
        var text = session.Text.Replace("\n", "\r\n", StringComparison.Ordinal);
        session.UpdateText("![again][axiom-import-image-" + hash + "]\r\n\r\n" + text);
        await service.SaveAsAsync(session, SecondDocument);
        Assert.DoesNotContain("\n", session.Text.Replace("\r\n", "", StringComparison.Ordinal));
        var assets = Assert.Single(Directory.GetDirectories(Path.GetDirectoryName(SecondDocument)!, "imported-assets-*"));
        Assert.Single(Directory.GetFiles(assets));
        Assert.Equal(ImageBytes, await File.ReadAllBytesAsync(ReferencedImagePath(session.Text, SecondDocument)));
    }

    private async Task<(DocumentService Service, DocumentSession Session)> SavedSessionAsync()
    {
        var state = new EditorStateStore(new AppDataPaths(Path.Combine(_root, "state")));
        await state.InitializeAsync();
        var service = new DocumentService(new FileDocumentStore(extractImportImages: true), state, state);
        var session = service.NewDocument();
        var hash = Convert.ToHexStringLower(SHA256.HashData(ImageBytes));
        session.UpdateText("# Images\n\n![image][axiom-import-image-" + hash + "]\n\n[axiom-import-image-" + hash
            + "]: data:image/png;base64," + Convert.ToBase64String(ImageBytes) + "\n");
        await service.SaveAsAsync(session, FirstDocument);
        return (service, session);
    }

    [Fact]
    public async Task AFailureAfterPreparingAnEarlierImageRemovesOnlyTheNewOwnedAssets()
    {
        var (service, session) = await SavedSessionAsync();
        var secondBytes = ImageBytes.Append((byte)1).ToArray();
        var secondHash = Convert.ToHexStringLower(SHA256.HashData(secondBytes));
        session.UpdateText(session.Text + "\n![second][axiom-import-image-" + secondHash + "]\n\n[axiom-import-image-" + secondHash
            + "]: data:image/png;base64," + Convert.ToBase64String(secondBytes) + "\n");
        await service.SaveAsync(session);
        var definition = Regex.Match(session.Text, @"(?m)^\[axiom-import-image-" + secondHash + @"\]: (?<path>[^\r\n]+)");
        var secondAsset = Path.Combine(Path.GetDirectoryName(FirstDocument)!, definition.Groups["path"].Value);
        var edited = secondBytes.Append((byte)2).ToArray();
        await File.WriteAllBytesAsync(secondAsset, edited);
        var originalMarkdown = await File.ReadAllBytesAsync(FirstDocument);
        Directory.CreateDirectory(Path.GetDirectoryName(SecondDocument)!);
        await File.WriteAllTextAsync(SecondDocument, "retained destination");
        await Assert.ThrowsAsync<IOException>(() => service.SaveAsAsync(session, SecondDocument));
        Assert.Equal("retained destination", await File.ReadAllTextAsync(SecondDocument));
        Assert.Empty(Directory.GetDirectories(Path.GetDirectoryName(SecondDocument)!, "imported-assets-*"));
        Assert.Equal(edited, await File.ReadAllBytesAsync(secondAsset));
        Assert.Equal(originalMarkdown, await File.ReadAllBytesAsync(FirstDocument));
    }

    [Fact]
    public async Task InvalidImageDimensionsCannotReplaceAnExistingDestination()
    {
        var (service, session) = await SavedSessionAsync();
        var bytes = ImageBytes;
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(16, 4), 9000);
        var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
        session.UpdateText("![oversized][axiom-import-image-" + hash + "]\n\n[axiom-import-image-" + hash + "]: data:image/png;base64," + Convert.ToBase64String(bytes) + "\n");
        var draft = session.Text;
        Directory.CreateDirectory(Path.GetDirectoryName(SecondDocument)!);
        await File.WriteAllTextAsync(SecondDocument, "retained destination");
        await Assert.ThrowsAsync<IOException>(() => service.SaveAsAsync(session, SecondDocument));
        Assert.Equal(draft, session.Text);
        Assert.True(session.IsDirty);
        Assert.Equal("retained destination", await File.ReadAllTextAsync(SecondDocument));
        Assert.Empty(Directory.GetDirectories(Path.GetDirectoryName(SecondDocument)!, "imported-assets-*"));
    }

    [Fact]
    public async Task AggregateImageLimitCleansPreparedAssetsAndRetainsTheWorkingDraft()
    {
        var (service, session) = await SavedSessionAsync();
        var text = new System.Text.StringBuilder("# Bounded images\n\n");
        for (var index = 0; index < 3; index++)
        {
            var bytes = ImageBytes;
            Array.Resize(ref bytes, 1_500_000);
            bytes[^1] = (byte)index;
            var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
            text.Append("![image][axiom-import-image-").Append(hash).Append("]\n\n[axiom-import-image-").Append(hash)
                .Append("]: data:image/png;base64,").Append(Convert.ToBase64String(bytes)).Append('\n');
        }
        session.UpdateText(text.ToString());
        var draft = session.Text;
        Directory.CreateDirectory(Path.GetDirectoryName(SecondDocument)!);
        await File.WriteAllTextAsync(SecondDocument, "retained destination");
        await Assert.ThrowsAsync<IOException>(() => service.SaveAsAsync(session, SecondDocument));
        Assert.Equal(draft, session.Text);
        Assert.True(session.IsDirty);
        Assert.Equal("retained destination", await File.ReadAllTextAsync(SecondDocument));
        Assert.Empty(Directory.GetDirectories(Path.GetDirectoryName(SecondDocument)!, "imported-assets-*"));
    }

    private static string ReferencedImagePath(string text, string document)
    {
        var definition = Regex.Match(text, @"(?m)^\[axiom-import-image-[0-9a-f]{64}\]: (?<path>[^\r\n]+)");
        Assert.True(definition.Success);
        return Path.GetFullPath(Path.Combine(Path.GetDirectoryName(document)!, definition.Groups["path"].Value));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }
}
