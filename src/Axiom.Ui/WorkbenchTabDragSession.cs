namespace Axiom.Ui;

public sealed record WorkbenchTabDragSession<TTab>(string Token, TTab Source, object? Context) where TTab : class;
