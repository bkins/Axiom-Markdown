using Axiom.Core;

namespace Axiom.Markdown.Tests;

internal sealed class SearchFileStoreFixture(IReadOnlyDictionary<string, string> content, string? unreadable = null) : IDocumentFileStore
{
    internal int Reads { get; private set; }
    internal Func<CancellationToken, Task> BeforeRead { get; set; } = _ => Task.CompletedTask;

    public Task<MarkdownDiscoveryResult> ListMarkdownFilesAsync(string folder, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(new MarkdownDiscoveryResult(content.Keys.ToArray(), []));
    }

    public async Task<DocumentFile> ReadAsync(string path, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Reads++;
        await BeforeRead(cancellationToken);
        if (string.Equals(path, unreadable, StringComparison.OrdinalIgnoreCase)) throw new IOException("unreadable fixture");
        var text = content[path];
        return new DocumentFile(path, text, DateTimeOffset.UtcNow, text.Length);
    }

    public Task<DocumentFile> WriteAsync(string path, string text, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<bool> ExistsAsync(string path, CancellationToken cancellationToken = default) => Task.FromResult(content.ContainsKey(path));
}
