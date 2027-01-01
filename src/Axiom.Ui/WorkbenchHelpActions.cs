namespace Axiom.Ui;

public sealed record WorkbenchHelpActions(Action Close, Action<double>? Resize = null, Action? Walkthrough = null);
