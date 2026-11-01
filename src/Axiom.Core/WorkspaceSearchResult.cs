namespace Axiom.Core;

public sealed record WorkspaceSearchResult(string FullPath
                                         , string RelativePath
                                         , int    LineNumber
                                         , int    ColumnNumber
                                         , int    MatchOffset
                                         , string MatchedText
                                         , string Excerpt);
