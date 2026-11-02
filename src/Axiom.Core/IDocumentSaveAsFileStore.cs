namespace Axiom.Core;

/// <summary>Optional source-location context for stores that prepare document-owned save assets.</summary>
public interface IDocumentSaveAsFileStore
{
    Task<DocumentFile> WriteAsAsync(string?           sourcePath
                                  , string            destinationPath
                                  , string            text
                                  , CancellationToken cancellationToken = default);
}
