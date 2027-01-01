using System.Security.Cryptography;
using Axiom.Core;

namespace Axiom.Infrastructure;

public sealed class ImageAssetSnapshotService(string stateRoot)
{
    private readonly string _stateRoot = Path.GetFullPath(stateRoot);
    public static IReadOnlyList<string> FilePickerPatterns { get; } = ["*.png", "*.jpg", "*.jpeg", "*.gif", "*.bmp"];

    public async Task<ImageAssetSnapshot> ReadAsync(string path, CancellationToken cancellationToken = default)
    {
        FeatureAccess.Require(OptionalFeature.Import);
        path = Path.GetFullPath(path);
        if (path.StartsWith("\\\\", StringComparison.Ordinal)) throw new IOException("Choose a local image file; network paths are not imported by this action.");
        if (WorkspacePathBoundary.Contains(_stateRoot, path, includeRoot: true)) throw new IOException("Application state cannot be imported as an image.");
        SavedDocumentMoveService.RejectVersionControlPath(path);
        WorkspaceFileOperations.ValidateAncestors(Path.GetPathRoot(path)!, path);
        await using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 65536, FileOptions.Asynchronous);
        var bytes = await DocumentImportService.ReadBoundedAsync(input, DocumentImportService.MaximumImageBytes, cancellationToken);
        FeatureAccess.Require(OptionalFeature.Import);
        return FromBytes(bytes, Path.GetFileName(path));
    }

    public static ImageAssetSnapshot FromBytes(byte[] bytes, string name)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        if (bytes.Length > DocumentImportService.MaximumImageBytes) throw new IOException("Image exceeds the 2 MiB limit. Resize it before insertion.");
        var content = bytes.ToArray();
        var mediaType = DetectMediaType(content);
        try
        {
            DocumentImportService.ValidateImage(content, mediaType);
        }
        catch (OverflowException error)
        {
            throw new IOException("Image dimensions are invalid.", error);
        }
        var hash = Convert.ToHexStringLower(SHA256.HashData(content));
        var label = Path.GetFileNameWithoutExtension(name).Replace('-', ' ').Replace('_', ' ');
        label = string.Join(' ', label.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (label.Length == 0) label = "image";
        if (label.Length > 512) label = label[..512];
        return new("axiom-import-image-" + hash, "data:" + mediaType + ";base64," + Convert.ToBase64String(content), label, content.Length);
    }

    private static string DetectMediaType(byte[] bytes)
    {
        var content = bytes.AsSpan();
        if (content.Length >= 8 && content[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) return "image/png";
        if (content.Length >= 2 && content[0] == 255 && content[1] == 216) return "image/jpeg";
        if (content.Length >= 6 && (content[..6].SequenceEqual("GIF87a"u8) || content[..6].SequenceEqual("GIF89a"u8))) return "image/gif";
        if (content.Length >= 2 && content[..2].SequenceEqual("BM"u8)) return "image/bmp";
        throw new IOException("Choose a PNG, JPEG, GIF or BMP image. Other formats are not imported by this action.");
    }
}
