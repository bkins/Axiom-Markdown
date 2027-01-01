namespace Axiom.Ui;

public sealed record WorkbenchRecentItem<TValue>(string Key, string Label, TValue Value) where TValue : class;
