using Avalonia.Controls;
using Axiom.Infrastructure;
using Axiom.Ui;

namespace Axiom.App;

internal static class DocumentImportProgressWindow
{
    internal static Task<DocumentImportResult?> RunAsync(Window            owner
                                                       , string            path
                                                       , CancellationToken cancellation)
    {
        return WorkbenchImportProgressWindow<DocumentImportResult>.RunAsync(owner, path, cancellation
                                                                          , (source, token) => new DocumentImportService().ConvertAsync(source, token));
    }
}
