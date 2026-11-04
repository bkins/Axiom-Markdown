using System.Text.RegularExpressions;
using WeCantSpell.Hunspell;

namespace Axiom.Spelling;

public sealed partial class EnglishSpellingService
{
    private static readonly Lazy<WordList> Dictionary = new(() =>
    {
        var assembly = typeof(EnglishSpellingService).Assembly;
        using var words = assembly.GetManifestResourceStream("Axiom.Spelling.Assets.Spellcheck.en.dic")!;
        using var affixes = assembly.GetManifestResourceStream("Axiom.Spelling.Assets.Spellcheck.en.aff")!;
        return WordList.CreateFromStreams(words, affixes);
    });

    public bool Check(string word) => Dictionary.Value.Check(word);
    public IReadOnlyList<string> Suggest(string word) => Dictionary.Value.Suggest(word).Take(6).ToArray();

    public IReadOnlyList<SpellingIssue> FindIssues(string                                markdown
                                                 , IEnumerable<(int Offset, int Length)> proseRanges
                                                 , IEnumerable<string>                   ignoredWords
                                                 , CancellationToken                     cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(markdown);
        ArgumentNullException.ThrowIfNull(proseRanges);
        ArgumentNullException.ThrowIfNull(ignoredWords);
        cancellationToken.ThrowIfCancellationRequested();
        if (markdown.Length > 1_000_000) return [];
        var ignored = ignoredWords.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var issues = new List<SpellingIssue>();
        foreach (var range in proseRanges)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (range.Offset < 0 || range.Length <= 0 || range.Offset > markdown.Length - range.Length) continue;
            var prose = markdown.Substring(range.Offset, range.Length);
            var tokens = IgnoredTokenPattern().Matches(prose).Cast<Match>().ToArray();
            foreach (Match match in WordPattern().Matches(prose))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (tokens.Any(token => match.Index >= token.Index && match.Index < token.Index + token.Length)) continue;
                var word = match.Value;
                if (word.Length is < 2 or > 80 || ignored.Contains(word) || Check(word)) continue;
                issues.Add(new(range.Offset + match.Index, word.Length, word));
                if (issues.Count == 1000) return issues;
            }
        }
        return issues;
    }

    [GeneratedRegex(@"\b\p{L}+(?:['’]\p{L}+)*\b", RegexOptions.CultureInvariant)]
    private static partial Regex WordPattern();
    [GeneratedRegex(@"\b(?:[A-Za-z][A-Za-z0-9+.-]*://|www\.)\S+|\b[\w.+-]+@[\w.-]+\.\w+\b", RegexOptions.CultureInvariant)]
    private static partial Regex IgnoredTokenPattern();
}
