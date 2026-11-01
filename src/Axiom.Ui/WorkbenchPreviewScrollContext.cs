using AvaloniaEdit;

namespace Axiom.Ui;

public sealed record WorkbenchPreviewScrollContext(TextEditor Editor, string Token, string Source, object DocumentIdentity);
