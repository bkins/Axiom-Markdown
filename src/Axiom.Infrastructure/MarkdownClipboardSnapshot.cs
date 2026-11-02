namespace Axiom.Infrastructure;

public sealed class MarkdownClipboardSnapshot
{
    internal MarkdownClipboardSnapshot(string                               name
                                     , bool                                 directory
                                     , IReadOnlyList<string>                directories
                                     , IReadOnlyList<MarkdownClipboardFile> files)
    {
        Name        = name;
        IsDirectory = directory;
        Directories = directories;
        Files       = files;
    }

    public string Name { get; }
    public bool IsDirectory { get; }
    public int FileCount => Files.Count;
    public int DirectoryCount => Directories.Count;
    public long TotalBytes => Files.Sum(file => (long)file.Content.Length);
    internal IReadOnlyList<string> Directories { get; }
    internal IReadOnlyList<MarkdownClipboardFile> Files { get; }
}
