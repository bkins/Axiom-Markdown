using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Axiom.Core;

namespace Axiom.Infrastructure;

internal static partial class ImportedImageDefinitionReader
{
    internal static Task<PreparedImportedImage?> ReadAsync(string            definition
                                                         , string?           sourcePath
                                                         , string            destinationPath
                                                         , CancellationToken cancellation)
    {
        var readLocal = sourcePath is null || !WorkspacePathBoundary.Comparer.Equals(Path.GetDirectoryName(Path.GetFullPath(sourcePath))
                                                                                   , Path.GetDirectoryName(Path.GetFullPath(destinationPath)));
        return ReadCoreAsync(definition, sourcePath, readLocal, cancellation);
    }

    internal static Task<PreparedImportedImage?> ValidateAsync(string definition, string? sourcePath, CancellationToken cancellation)
    {
        return ReadCoreAsync(definition, sourcePath, readLocal: true, cancellation);
    }

    private static async Task<PreparedImportedImage?> ReadCoreAsync(string            definition
                                                                  , string?           sourcePath
                                                                  , bool              readLocal
                                                                  , CancellationToken cancellation)
    {
        var embedded = EmbeddedDefinition().Match(definition);
        byte[] bytes;
        string mediaType;
        string expectedHash;
        if (embedded.Success)
        {
            var encoded = embedded.Groups["bytes"].Value;
            if (encoded.Length > (DocumentImportService.MaximumImageBytes + 2) / 3 * 4) throw new IOException("Imported image exceeds the 2 MiB save limit.");
            try
            {
                bytes = Convert.FromBase64String(encoded);
            }
            catch (FormatException error)
            {
                throw new IOException("The embedded imported image is invalid. Retain the draft and import the original again.", error);
            }
            mediaType = "image/" + embedded.Groups["type"].Value;
            expectedHash = embedded.Groups["hash"].Value;
        }
        else
        {
            var owned = OwnedDefinition().Match(definition);
            if (!owned.Success) return null;
            var sourceDirectory = sourcePath is null ? null : Path.GetDirectoryName(Path.GetFullPath(sourcePath));
            if (!readLocal) return null;
            if (sourceDirectory is null) throw new IOException("An owned image reference has no original document location. Reimport the image before Save As.");
            var relative = owned.Groups["path"].Value;
            var local = OwnedPath().Match(relative);
            if (!local.Success || local.Groups["hash"].Value != owned.Groups["hash"].Value)
            {
                throw new IOException("An owned image reference was changed or escapes its asset folder. Reimport it before Save As; nothing was replaced.");
            }
            var path = Path.GetFullPath(Path.Combine(sourceDirectory, relative.Replace('/', Path.DirectorySeparatorChar)));
            if (!WorkspacePathBoundary.Contains(sourceDirectory, path)) throw new IOException("The owned image must remain beneath its original document folder.");
            WorkspaceFileOperations.ValidateAncestors(Path.GetPathRoot(path)!, path);
            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 65536, FileOptions.Asynchronous);
            bytes = await DocumentImportService.ReadBoundedAsync(stream, DocumentImportService.MaximumImageBytes, cancellation);
            var extension = local.Groups["type"].Value;
            mediaType = "image/" + (extension is "jpg" or "jpeg" ? "jpeg" : extension);
            expectedHash = owned.Groups["hash"].Value;
        }
        cancellation.ThrowIfCancellationRequested();
        if (bytes.Length > DocumentImportService.MaximumImageBytes) throw new IOException("Imported image exceeds the 2 MiB save limit.");
        var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
        if (hash != expectedHash) throw new IOException("Imported image integrity check failed. Retain the original/draft and reimport the image; nothing was replaced.");
        DocumentImportService.ValidateImage(bytes, mediaType);
        return new(bytes, mediaType, hash);
    }

    [GeneratedRegex(@"\A\[axiom-import-image-(?<hash>[0-9a-f]{64})\]: data:image/(?<type>png|jpeg|gif|bmp);base64,(?<bytes>[A-Za-z0-9+/=]+)\z")]
    private static partial Regex EmbeddedDefinition();

    [GeneratedRegex(@"\A\[axiom-import-image-(?<hash>[0-9a-f]{64})\]: (?<path>[^\r\n]+)\z")]
    private static partial Regex OwnedDefinition();

    [GeneratedRegex(@"\Aimported-assets-[0-9a-f]{32}/(?<hash>[0-9a-f]{64})\.(?<type>png|jpg|jpeg|gif|bmp)\z")]
    private static partial Regex OwnedPath();
}
