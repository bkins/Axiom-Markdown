using Axiom.Core;

namespace Axiom.Infrastructure;

public sealed record MarkdownBatchPlan(string                           Root
                                     , MarkdownBatchOperation           Operation
                                     , IReadOnlyList<MarkdownBatchItem> Items
                                     , IReadOnlyList<string>            DocumentsToOpen
                                     , string?                          DestinationFolderRelative);
