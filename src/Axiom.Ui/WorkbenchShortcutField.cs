namespace Axiom.Ui;

public sealed record WorkbenchShortcutField(string  Id
                                          , string  Title
                                          , string? DefaultGesture
                                          , string? CurrentGesture
                                          , bool    IsReadOnly = false);
