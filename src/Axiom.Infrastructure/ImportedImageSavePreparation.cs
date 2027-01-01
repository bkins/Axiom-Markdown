using Markdig;
using Markdig.Syntax;

namespace Axiom.Infrastructure;

/// <summary>Prepares owned image assets for explicit Save/Save As while retaining original files.</summary>
internal sealed class ImportedImageSavePreparation : IDisposable
{
    private readonly List<string> _ownedFiles = [];
    private string? _ownedDirectory;
    public string Text { get; private set; }
    public bool Committed { get; set; }

    private ImportedImageSavePreparation(string text) => Text = text;
    public static async Task<ImportedImageSavePreparation> CreateAsync(string            path
                                                                     , string            text
                                                                     , CancellationToken cancellation
                                                                     , string?           sourcePath = null)
    {
        var result = new ImportedImageSavePreparation(text);
        try
        {
            if (!text.Contains("[axiom-import-image-", StringComparison.Ordinal))
            {
                return result;
            }

            // Only genuine top-level reference definitions qualify; fenced/indented examples remain untouched.
            var document = Markdown.Parse(text);
            var definitions = document.OfType<LinkReferenceDefinitionGroup>().SelectMany(group => group.Links.Values).ToArray();
            var replacements = new List<(int Start, int Length, string Value)>();
            var totalImageBytes = 0;
            foreach (var definition in definitions)
            {
                cancellation.ThrowIfCancellationRequested();
                if (definition.Span.Start < 0 || definition.Span.End >= text.Length)
                {
                    continue;
                }

                var originalSpan = text.Substring(definition.Span.Start, definition.Span.Length);
                var original = originalSpan.TrimEnd('\r', '\n');
                var asset = await ImportedImageDefinitionReader.ReadAsync(original, sourcePath, path, cancellation);
                if (asset is null)
                {
                    continue;
                }
                totalImageBytes += asset.Bytes.Length;
                if (totalImageBytes > 4 * 1024 * 1024)
                {
                    throw new IOException("Imported images exceed the total 4 MiB save limit. Retain the draft and reduce its images.");
                }
                if (result._ownedDirectory is null)
                {
                    var parent = Path.GetDirectoryName(Path.GetFullPath(path))!;
                    WorkspaceFileOperations.ValidateAncestors(Path.GetPathRoot(parent)!, parent);
                    var folder = Path.Combine(parent, "imported-assets-" + Guid.NewGuid().ToString("N"));
                    if (Directory.Exists(folder) || File.Exists(folder))
                    {
                        throw new IOException("Import asset destination already exists.");
                    }

                    Directory.CreateDirectory(folder);
                    result._ownedDirectory = folder;
                }

                var type = asset.MediaType["image/".Length..];
                var extension = type == "jpeg" ? "jpg" : type;
                var imagePath = Path.Combine(result._ownedDirectory, asset.Hash + "." + extension);
                if (!result._ownedFiles.Contains(imagePath, StringComparer.Ordinal))
                {
                    await using var output = new FileStream(imagePath
                                                          , FileMode.CreateNew
                                                          , FileAccess.Write
                                                          , FileShare.None);
                    result._ownedFiles.Add(imagePath);
                    await output.WriteAsync(asset.Bytes, cancellation);
                    await output.FlushAsync(cancellation);
                }

                var relative = Path.GetFileName(result._ownedDirectory) + "/" + Path.GetFileName(imagePath);
                var newline = originalSpan.EndsWith("\r\n", StringComparison.Ordinal) ? "\r\n"
                    : originalSpan.EndsWith('\n') ? "\n" : originalSpan.EndsWith('\r') ? "\r" : "";
                replacements.Add((definition.Span.Start, definition.Span.Length, $"[axiom-import-image-{asset.Hash}]: {relative}" + newline));
            }

            foreach (var replacement in replacements.OrderByDescending(item => item.Start))
            {
                result.Text = result.Text.Remove(replacement.Start, replacement.Length).Insert(replacement.Start
                                                                                             , replacement.Value);
            }

            return result;
        }
        catch
        {
            result.Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        if (Committed)
        {
            return;
        }

        foreach (var file in _ownedFiles)
        {
            if (File.Exists(file))
            {
                File.Delete(file);
            }
        }

        if (_ownedDirectory is not null && Directory.Exists(_ownedDirectory) && !Directory.EnumerateFileSystemEntries(_ownedDirectory).Any())
        {
            Directory.Delete(_ownedDirectory);
        }
    }

}
