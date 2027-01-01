namespace Axiom.Infrastructure;

public sealed record MarkdownBatchItem(string  SourceRelative
                                     , bool    IsDocument
                                     , string? DestinationRelative
                                     , string? ReviewedHash);
