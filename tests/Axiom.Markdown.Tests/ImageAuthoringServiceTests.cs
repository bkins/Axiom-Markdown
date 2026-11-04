using System.Security.Cryptography;
using Axiom.Core;
using Axiom.Infrastructure;
using Xunit;

namespace Axiom.Markdown.Tests;

[Collection("Image feature policy")]
public sealed class ImageAuthoringServiceTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "AxiomImageAuthoring-" + Guid.NewGuid().ToString("N"));
    private readonly IReadOnlyDictionary<OptionalFeature, FeatureDecision> _previous;
    private static byte[] Png => Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aBv8AAAAASUVORK5CYII=");
    private static ImageAssetSnapshot Image => ImageAssetSnapshotService.FromBytes(Png, "test-image.png");

    public ImageAuthoringServiceTests()
    {
        _previous = Enum.GetValues<OptionalFeature>().ToDictionary(feature => feature, FeatureAccess.Evaluate);
        FeatureAccess.Initialize(_ => new(true, "Allowed in isolated image tests."));
        Directory.CreateDirectory(_root);
    }

    [Fact]
    public async Task SnapshotReadsOriginalBytesWithoutWritingAssetsAndDoesNotRetainTheCallerBuffer()
    {
        var path = Path.Combine(_root, "image.png");
        await File.WriteAllBytesAsync(path, Png);
        var snapshot = await new ImageAssetSnapshotService(Path.Combine(_root, "state")).ReadAsync(path);
        var bytes = Png;
        var memory = ImageAssetSnapshotService.FromBytes(bytes, "test-image.png");
        bytes[0] = 0;
        Assert.Equal(Image.DataUri, memory.DataUri);
        Assert.Equal(snapshot.ReferenceId, memory.ReferenceId);
        Assert.Equal(Png, await File.ReadAllBytesAsync(path));
        Assert.Single(Directory.GetFiles(_root));
        Assert.Empty(Directory.GetDirectories(_root));
    }

    [Fact]
    public async Task PolicyDenialPrecedesAnyFileReadOrInsertion()
    {
        FeatureAccess.Initialize(_ => new(false, "Organization policy denies import."));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => new ImageAssetSnapshotService(_root).ReadAsync(Path.Combine(_root, "not-present.png")));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => new MarkdownImageInsertionService().ReviewAsync("source", 0, 0, Image, null));
        Assert.Empty(Directory.GetFileSystemEntries(_root));
    }

    [Fact]
    public async Task ApplicationStateAndVersionControlSourcesAreRefused()
    {
        var state = Path.Combine(_root, "state");
        var versionControl = Path.Combine(_root, ".git");
        Directory.CreateDirectory(state);
        Directory.CreateDirectory(versionControl);
        var stateImage = Path.Combine(state, "image.png");
        var controlImage = Path.Combine(versionControl, "image.png");
        await File.WriteAllBytesAsync(stateImage, Png);
        await File.WriteAllBytesAsync(controlImage, Png);
        var service = new ImageAssetSnapshotService(state);
        await Assert.ThrowsAsync<IOException>(() => service.ReadAsync(stateImage));
        await Assert.ThrowsAsync<IOException>(() => service.ReadAsync(controlImage));
    }

    [Fact]
    public void OversizedMalformedAndExcessiveDimensionImagesAreRefused()
    {
        Assert.Throws<IOException>(() => ImageAssetSnapshotService.FromBytes(new byte[DocumentImportService.MaximumImageBytes + 1], "large.png"));
        Assert.Throws<IOException>(() => ImageAssetSnapshotService.FromBytes("<svg><script/></svg>"u8.ToArray(), "image.svg"));
        var bytes = Png;
        System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(16, 4), 9000);
        Assert.Throws<IOException>(() => ImageAssetSnapshotService.FromBytes(bytes, "oversized.png"));
    }

    [Fact]
    public async Task SelectedCaptionBecomesEscapedAltTextAndTheDefinitionIsRecoverableWithoutAssetWrites()
    {
        const string source = "before caption [selected] after\r\n";
        var review = await new MarkdownImageInsertionService().ReviewAsync(source, 7, 18, Image, null);
        Assert.False(review.RequiresReferenceRefresh);
        Assert.Contains("![caption \\[selected\\]][" + Image.ReferenceId + "]", review.Edit.Text);
        Assert.Contains("[" + Image.ReferenceId + "]: " + Image.DataUri, review.Edit.Text);
        Assert.StartsWith("before ", review.Edit.Text);
        Assert.Contains(" after\r\n", review.Edit.Text);
        Assert.DoesNotContain("\n", review.Edit.Text.Replace("\r\n", "", StringComparison.Ordinal));
        Assert.Empty(Directory.GetFileSystemEntries(_root));
    }

    [Fact]
    public async Task IdentityLinesAndReferenceDefinitionsCannotBeReplacedByAnImage()
    {
        var source = DocumentIdCodec.Enroll("# Body\n", Guid.NewGuid());
        await Assert.ThrowsAsync<IOException>(() => new MarkdownImageInsertionService().ReviewAsync(source, 1, 0, Image, null));
        var first = await new MarkdownImageInsertionService().ReviewAsync("body\n", 0, 0, Image, null);
        var definition = first.Edit.Text.IndexOf("[" + Image.ReferenceId + "]: ", StringComparison.Ordinal);
        await Assert.ThrowsAsync<IOException>(() => new MarkdownImageInsertionService().ReviewAsync(first.Edit.Text, definition + 2, 0, Image, null));
    }

    [Fact]
    public async Task RepeatedInsertionReusesOneVerifiedDefinition()
    {
        var service = new MarkdownImageInsertionService();
        var first = await service.ReviewAsync("body\n", 0, 0, Image, null);
        var second = await service.ReviewAsync(first.Edit.Text, 0, 0, Image, null);
        Assert.False(second.RequiresReferenceRefresh);
        Assert.Equal(1, second.Edit.Text.Split("[" + Image.ReferenceId + "]: ", StringSplitOptions.None).Length - 1);
    }

    [Fact]
    public async Task ChangedExistingImageRequiresExplicitReferenceRefreshApproval()
    {
        var source = "body\n\n![old][" + Image.ReferenceId + "]\n\n[" + Image.ReferenceId + "]: ../unavailable.png\n";
        var review = await new MarkdownImageInsertionService().ReviewAsync(source, 0, 0, Image, Path.Combine(_root, "document.md"));
        Assert.True(review.RequiresReferenceRefresh);
        Assert.Contains("every occurrence", review.Warning);
        Assert.Contains(Image.DataUri, review.Edit.Text);
        Assert.Empty(Directory.GetFileSystemEntries(_root));
    }

    [Fact]
    public async Task AggregateImageLimitIsEnforcedBeforeTheBufferBecomesUnsavable()
    {
        var service = new MarkdownImageInsertionService();
        var source = "body\n";
        for (var index = 0; index < 2; index++)
        {
            var bytes = Png;
            Array.Resize(ref bytes, 1_500_000);
            bytes[^1] = (byte)index;
            var review = await service.ReviewAsync(source, 0, 0, ImageAssetSnapshotService.FromBytes(bytes, "image.png"), null);
            source = review.Edit.Text;
        }
        var third = Png;
        Array.Resize(ref third, 1_500_000);
        third[^1] = 2;
        await Assert.ThrowsAsync<IOException>(() => service.ReviewAsync(source, 0, 0, ImageAssetSnapshotService.FromBytes(third, "image.png"), null));
    }

    public void Dispose()
    {
        FeatureAccess.Initialize(feature => _previous[feature]);
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }
}
