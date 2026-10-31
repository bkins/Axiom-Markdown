namespace Axiom.Infrastructure;

public sealed record KeyboardShortcutPreferences
{
    public int FormatVersion { get; init; } = 1;
    public Dictionary<string, string?> Overrides { get; init; } = new(StringComparer.Ordinal);
}
