namespace Axiom.Infrastructure;

public sealed record SavedDocumentMovePlan(string WorkspaceRoot
                                         , string Source
                                         , string Destination
                                         , string ReviewedHash);
