namespace Axiom.Infrastructure;

public static class WorkspaceActivation
{
    public const string Option = "--open-workspace";
    private const string Prefix = "workspace:";

    public static bool IsWorkspace(string? request) => request?.StartsWith(Prefix, StringComparison.Ordinal) == true;

    public static string Encode(string folder) => Prefix + folder;

    public static bool TryGetFolder(string? request, out string folder)
    {
        folder = string.Empty;
        if (request is null || !IsWorkspace(request))
        {
            return false;
        }

        var target = request[Prefix.Length..];
        if (target.Length < 3 || !char.IsAsciiLetter(target[0]) || target[1] != ':' ||
            (target[2] != Path.DirectorySeparatorChar && target[2] != Path.AltDirectorySeparatorChar) || target.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
        {
            return false;
        }

        folder = Path.GetFullPath(target);
        return Directory.Exists(folder);
    }
}