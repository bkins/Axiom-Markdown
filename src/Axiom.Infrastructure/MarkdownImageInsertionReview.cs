using Axiom.Core;

namespace Axiom.Infrastructure;

public sealed record MarkdownImageInsertionReview(MarkdownEditResult Edit
                                                , bool               RequiresReferenceRefresh
                                                , string?            Warning);
