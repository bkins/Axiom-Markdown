using System.Security.Cryptography;
using System.Text;

namespace Axiom.Infrastructure;

internal static class WorkspaceContentFingerprint
{
    internal static async Task<string> FileAsync(string path, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(path
                                              , FileMode.Open
                                              , FileAccess.Read
                                              , FileShare.Read
                                              , 65536
                                              , FileOptions.Asynchronous | FileOptions.SequentialScan);
        return Convert.ToHexString(await SHA256.HashDataAsync(stream, cancellationToken));
    }

    internal static async Task<string> ItemAsync(string            root
                                               , string            source
                                               , bool              directory
                                               , CancellationToken cancellationToken)
    {
        if (!directory) return await FileAsync(source, cancellationToken);
        var entries = new List<(string Path, bool Directory)>();
        var pending = new Stack<string>();
        pending.Push(source);
        while (pending.TryPop(out var current))
        {
            cancellationToken.ThrowIfCancellationRequested();
            MarkdownWorkspaceOperations.ValidateAncestors(root, current);
            foreach (var entry in Directory.EnumerateFileSystemEntries(current))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var attributes = File.GetAttributes(entry);
                if (attributes.HasFlag(FileAttributes.ReparsePoint) || MarkdownWorkspaceOperations.IsVersionControlDirectory(Path.GetFileName(entry)))
                {
                    throw new IOException("Linked or version-control contents cannot participate in a batch mutation.");
                }
                var folder = attributes.HasFlag(FileAttributes.Directory);
                entries.Add((entry, folder));
                if (folder) pending.Push(entry);
            }
        }
        using var fingerprint = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var entry in entries.OrderBy(entry => entry.Path, Axiom.Core.WorkspacePathBoundary.Comparer))
        {
            cancellationToken.ThrowIfCancellationRequested();
            MarkdownWorkspaceOperations.ValidateAncestors(root, entry.Path);
            var relative = Path.GetRelativePath(source, entry.Path).Replace(Path.DirectorySeparatorChar, '/');
            var hash = entry.Directory ? "directory" : await FileAsync(entry.Path, cancellationToken);
            fingerprint.AppendData(Encoding.UTF8.GetBytes(relative + "\0" + hash + "\0"));
        }
        return Convert.ToHexString(fingerprint.GetHashAndReset());
    }
}
