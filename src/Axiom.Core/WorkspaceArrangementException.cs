namespace Axiom.Core;

public sealed class WorkspaceArrangementException(string message, Exception innerException)
    : IOException(message, innerException);
