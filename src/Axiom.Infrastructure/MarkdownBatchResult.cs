namespace Axiom.Infrastructure;

public sealed record MarkdownBatchResult(IReadOnlyList<MarkdownBatchItem> Completed, bool Canceled, string? Error)
{
    public bool Succeeded => !Canceled && Error is null;
}
