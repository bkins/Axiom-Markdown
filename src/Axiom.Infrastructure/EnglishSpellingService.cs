using Axiom.Core;
using Axiom.Spelling;

namespace Axiom.Infrastructure;

public sealed class EnglishSpellingService
{
    private readonly Axiom.Spelling.EnglishSpellingService _shared = new();

    public bool Check(string word) => _shared.Check(word);
    public IReadOnlyList<string> Suggest(string word) => _shared.Suggest(word);

    public IReadOnlyList<SpellingIssue> FindIssues(string              markdown
                                                 , IEnumerable<string> ignoredWords
                                                 , CancellationToken   cancellationToken = default)
    {
        if (markdown.Length > 1_000_000) return [];
        return _shared.FindIssues(markdown, MarkdownProseRanges.Read(markdown), ignoredWords, cancellationToken);
    }
}
