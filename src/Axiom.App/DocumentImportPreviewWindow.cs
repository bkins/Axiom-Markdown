using Axiom.Infrastructure;
using Axiom.Ui;

namespace Axiom.App;

internal sealed class DocumentImportPreviewWindow(DocumentImportResult result)
    : WorkbenchImportPreviewWindow(result.SourcePath, result.Markdown, result.Warnings);
