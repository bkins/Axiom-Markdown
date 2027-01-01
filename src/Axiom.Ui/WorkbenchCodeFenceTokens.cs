namespace Axiom.Ui;

public static class WorkbenchCodeFenceTokens
{
    public static IReadOnlyList<WorkbenchCodeToken> Build(string                                              source
                                                        , IEnumerable<WorkbenchCodeFence>                   fences
                                                        , Func<string?, bool>                               supportsLanguage
                                                        , Func<string, IReadOnlyList<WorkbenchCodeToken>> tokenize)
    {
        ArgumentNullException.ThrowIfNull(source);
        var result = new List<WorkbenchCodeToken>();
        foreach (var fence in fences.Where(fence => supportsLanguage(fence.Language)))
        {
            if (fence.Offset < 0 || fence.Length <= 0 || fence.Offset > source.Length - fence.Length) continue;
            var end = fence.Offset + fence.Length;
            var firstBreak = source.IndexOf('\n', fence.Offset, fence.Length);
            if (firstBreak < 0) continue;
            var opening = source[fence.Offset..firstBreak].TrimStart();
            if (opening.Length == 0 || opening[0] is not ('`' or '~')) continue;
            var marker = opening[0];
            var count = opening.TakeWhile(character => character == marker).Count();
            if (count < 3) continue;
            var start = firstBreak + 1;
            var tailEnd = end;
            while (tailEnd > start && source[tailEnd - 1] is '\n' or '\r') tailEnd--;
            var lastBreak = tailEnd > start ? source.LastIndexOf('\n', tailEnd - 1, tailEnd - start) : -1;
            var lastStart = lastBreak < start ? start : lastBreak + 1;
            var closing = source[lastStart..tailEnd].Trim();
            if (closing.Length >= count && closing.All(character => character == marker)) end = lastStart;
            if (end <= start) continue;
            foreach (var token in tokenize(source[start..end]))
            {
                if (token.Offset < 0 || token.Length <= 0 || token.Offset > end - start - token.Length) continue;
                result.Add(token with { Offset = start + token.Offset });
            }
        }
        return result.OrderBy(token => token.Offset).ToArray();
    }
}
