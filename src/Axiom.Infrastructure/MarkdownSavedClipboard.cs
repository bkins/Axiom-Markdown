using System.Text;
using Axiom.Core;

namespace Axiom.Infrastructure;

public sealed class MarkdownSavedClipboard(string stateRoot)
{
    private const int MaximumEntries = 1024;
    private const int MaximumBytes   = 64 * 1024 * 1024;
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private readonly MarkdownWorkspaceOperations _operations = new();
    private readonly string _stateRoot = Path.GetFullPath(stateRoot);

    public async Task<MarkdownClipboardSnapshot> CaptureAsync(string            root
                                                            , string            relative
                                                            , CancellationToken cancellationToken = default)
    {
        root = ValidateRoot(root);
        var source = _operations.Resolve(root, relative);
        var directory = Directory.Exists(source);
        RequireOutsideState(source, directory);
        if (!directory) MarkdownWorkspaceOperations.RequireMarkdown(source);
        var directories = new List<string>();
        var paths = new List<string>();
        var pending = new Stack<string>();
        if (directory) pending.Push(source);
        else paths.Add(source);
        while (pending.TryPop(out var current))
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (var entry in Directory.EnumerateFileSystemEntries(current))
            {
                _operations.Resolve(root, Path.GetRelativePath(root, entry));
                if (directories.Count + paths.Count >= MaximumEntries) throw new IOException("Copy is limited to 1024 files and folders.");
                if (Directory.Exists(entry))
                {
                    directories.Add(Path.GetRelativePath(source, entry));
                    pending.Push(entry);
                }
                else paths.Add(entry);
            }
        }
        var files = new List<MarkdownClipboardFile>();
        var remaining = MaximumBytes;
        foreach (var path in paths)
        {
            var content = await ReadBoundedAsync(path, remaining, cancellationToken);
            remaining -= content.Length;
            if (IsMarkdown(path)) DecodeMarkdown(content);
            files.Add(new(directory ? Path.GetRelativePath(source, path) : "", content));
        }
        foreach (var file in files)
        {
            var path = directory ? Path.Combine(source, file.RelativePath) : source;
            var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(file.Content));
            if (hash != await WorkspaceContentFingerprint.FileAsync(path, cancellationToken))
            {
                throw new IOException("Saved content changed while copying. Copy again; the prior snapshot was retained.");
            }
        }
        return new(Path.GetFileName(source), directory, directories.ToArray(), files.ToArray());
    }

    public string ReviewDestination(string                    root
                                  , string                    relative
                                  , MarkdownClipboardSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        root = ValidateRoot(root);
        var destination = _operations.Resolve(root, relative);
        RequireOutsideState(destination, snapshot.IsDirectory);
        if (!snapshot.IsDirectory) MarkdownWorkspaceOperations.RequireMarkdown(destination);
        if (File.Exists(destination) || Directory.Exists(destination)) throw new IOException("The destination already exists; nothing was overwritten.");
        if (!Directory.Exists(Path.GetDirectoryName(destination))) throw new DirectoryNotFoundException("Choose an existing destination folder.");
        return destination;
    }

    public async Task<string> PasteAsync(string                    root
                                       , string                    relative
                                       , MarkdownClipboardSnapshot snapshot
                                       , CancellationToken         cancellationToken = default)
    {
        var destination = ReviewDestination(root, relative, snapshot);
        var parent = Path.GetDirectoryName(destination)!;
        var staging = Path.Combine(parent, ".axiom-copy-" + Guid.NewGuid().ToString("N"));
        var ownsStaging = false;
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (Directory.Exists(staging) || File.Exists(staging)) throw new IOException("The temporary copy location is unavailable.");
            Directory.CreateDirectory(staging);
            ownsStaging = true;
            if (snapshot.IsDirectory)
            {
                foreach (var directory in snapshot.Directories) Directory.CreateDirectory(Path.Combine(staging, directory));
                foreach (var file in snapshot.Files)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await WriteNewAsync(Path.Combine(staging, file.RelativePath), CopyContent(file, file.RelativePath), cancellationToken);
                }
            }
            else await WriteNewAsync(Path.Combine(staging, "content"), CopyContent(snapshot.Files.Single(), snapshot.Name), cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            ReviewDestination(root, relative, snapshot);
            if (snapshot.IsDirectory) Directory.Move(staging, destination);
            else File.Move(Path.Combine(staging, "content"), destination, overwrite: false);
            return destination;
        }
        finally
        {
            // Only this operation's unique staging path is removed, never the reviewed destination.
            if (ownsStaging && Directory.Exists(staging)) Directory.Delete(staging, recursive: true);
        }
    }

    private string ValidateRoot(string root)
    {
        root = Path.GetFullPath(root);
        if (!Directory.Exists(root)) throw new DirectoryNotFoundException("Open an existing workspace folder.");
        SavedDocumentMoveService.RejectVersionControlPath(root);
        MarkdownWorkspaceOperations.ValidateAncestors(Path.GetPathRoot(root)!, root);
        return root;
    }

    private void RequireOutsideState(string path, bool directory)
    {
        if (WorkspacePathBoundary.Contains(_stateRoot, path, includeRoot: true)
            || directory && WorkspacePathBoundary.Contains(path, _stateRoot, includeRoot: true))
        {
            throw new IOException("Application state cannot participate in Copy or Paste.");
        }
    }

    private static bool IsMarkdown(string path)
    {
        return Path.GetExtension(path).ToLowerInvariant() is ".md" or ".markdown";
    }

    private static string DecodeMarkdown(byte[] content)
    {
        try
        {
            return StrictUtf8.GetString(content);
        }
        catch (DecoderFallbackException error)
        {
            throw new IOException("Copy requires valid UTF-8 Markdown; the saved original and prior snapshot were retained.", error);
        }
    }

    private static byte[] CopyContent(MarkdownClipboardFile file, string name)
    {
        if (!IsMarkdown(name)) return file.Content;
        var text = DecodeMarkdown(file.Content);
        return DocumentIdCodec.Find(text) is null ? file.Content : StrictUtf8.GetBytes(DocumentIdCodec.Reassign(text, Guid.NewGuid()));
    }

    private static async Task<byte[]> ReadBoundedAsync(string            path
                                                     , int               remaining
                                                     , CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 65536, FileOptions.Asynchronous);
        if (stream.Length > remaining) throw new IOException("Copy is limited to 64 MiB of saved content.");
        var content = new byte[checked((int)stream.Length)];
        await stream.ReadExactlyAsync(content, cancellationToken);
        var extra = new byte[1];
        if (await stream.ReadAsync(extra, cancellationToken) != 0) throw new IOException("A saved source changed while copying.");
        return content;
    }

    private static async Task WriteNewAsync(string            path
                                          , byte[]            content
                                          , CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, FileOptions.Asynchronous);
        await stream.WriteAsync(content, cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }
}
