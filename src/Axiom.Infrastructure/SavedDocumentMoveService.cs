using System.Security.Cryptography;
using Axiom.Core;

namespace Axiom.Infrastructure;

public sealed class SavedDocumentMoveService(string stateRoot)
{
    private readonly string                      _stateRoot  = Path.GetFullPath(stateRoot);
    private readonly MarkdownWorkspaceOperations _operations = new();

    public async Task<SavedDocumentMovePlan> ReviewAsync(string            workspaceRoot
                                                       , string            source
                                                       , string            destinationRelative
                                                       , CancellationToken cancellationToken = default)
    {
        var root = Path.GetFullPath(workspaceRoot);
        source = Path.GetFullPath(source);
        var destination = ValidateTarget(root, source, destinationRelative);
        var hash = await HashFileAsync(source, cancellationToken);
        return new(root, source, destination, hash);
    }

    public string ValidateTarget(string workspaceRoot, string source, string destinationRelative)
    {
        var root = Path.GetFullPath(workspaceRoot);
        source = Path.GetFullPath(source);
        if (!Directory.Exists(root)) throw new DirectoryNotFoundException("Open an existing workspace folder first.");
        if (!File.Exists(source)) throw new FileNotFoundException("The saved source file is missing.", source);
        RequireMarkdown(source);
        RejectVersionControlPath(root);
        RejectVersionControlPath(source);
        MarkdownWorkspaceOperations.ValidateAncestors(Path.GetPathRoot(root)!, root);
        MarkdownWorkspaceOperations.ValidateAncestors(Path.GetPathRoot(source)!, source);
        var destination = _operations.Resolve(root, destinationRelative);
        RequireMarkdown(destination);
        if (WorkspacePathBoundary.Contains(_stateRoot, source, includeRoot: true)
            || WorkspacePathBoundary.Contains(_stateRoot, destination, includeRoot: true))
        {
            throw new IOException("Application state cannot participate in a document move.");
        }
        if (File.Exists(destination) || Directory.Exists(destination)) throw new IOException("The destination already exists; nothing was overwritten.");
        if (!Directory.Exists(Path.GetDirectoryName(destination))) throw new DirectoryNotFoundException("Choose an existing destination folder.");
        return destination;
    }

    public async Task<string> ApplyAsync(SavedDocumentMovePlan plan, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var current = await ReviewAsync(plan.WorkspaceRoot
                                      , plan.Source
                                      , Path.GetRelativePath(plan.WorkspaceRoot, plan.Destination)
                                      , cancellationToken);
        if (!string.Equals(current.ReviewedHash, plan.ReviewedHash, StringComparison.Ordinal))
        {
            throw new IOException("The saved source changed since review. Nothing was moved or overwritten.");
        }
        cancellationToken.ThrowIfCancellationRequested();
        File.Move(current.Source, current.Destination, overwrite: false);
        return current.Destination;
    }

    private static async Task<string> HashFileAsync(string path, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 65536, FileOptions.Asynchronous | FileOptions.SequentialScan);
        return Convert.ToHexString(await SHA256.HashDataAsync(stream, cancellationToken));
    }

    private static void RequireMarkdown(string path)
    {
        if (Path.GetExtension(path).ToLowerInvariant() is not ".md" and not ".markdown") throw new IOException("Choose a saved .md or .markdown document.");
    }

    private static void RejectVersionControlPath(string path)
    {
        var parts = path.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Any(part => part.Equals(".git", StringComparison.OrdinalIgnoreCase)
            || part.Equals(".hg", StringComparison.OrdinalIgnoreCase) || part.Equals(".svn", StringComparison.OrdinalIgnoreCase)))
        {
            throw new IOException("Version-control metadata cannot participate in this move.");
        }
    }
}
