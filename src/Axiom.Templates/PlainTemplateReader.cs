using System.Text;

namespace Axiom.Templates;

public static class PlainTemplateReader
{
    public const int MaximumTemplateBytes = 4 * 1024 * 1024;

    public static async Task<string> ReadAsync(string path
                                             , CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var extension = Path.GetExtension(path);
        if (!extension.Equals(".md", StringComparison.OrdinalIgnoreCase) &&
            !extension.Equals(".markdown", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Choose a .md or .markdown template.", nameof(path));
        }

        await using var stream = new FileStream(path
                                              , FileMode.Open
                                              , FileAccess.Read
                                              , FileShare.Read
                                              , 64 * 1024
                                              , FileOptions.Asynchronous | FileOptions.SequentialScan);
        if (stream.Length > MaximumTemplateBytes)
            throw new IOException("The template exceeds the 4 MiB review limit.");

        using var content = new MemoryStream();
        var buffer = new byte[64 * 1024];
        int read;
        while ((read = await stream.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (content.Length + read > MaximumTemplateBytes)
                throw new IOException("The template grew beyond the 4 MiB review limit.");
            await content.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }

        content.Position = 0;
        using var reader = new StreamReader(content
                                          , new UTF8Encoding(false, true)
                                          , true);
        return await reader.ReadToEndAsync(cancellationToken);
    }
}
