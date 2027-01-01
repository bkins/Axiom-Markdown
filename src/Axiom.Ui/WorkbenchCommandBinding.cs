using Avalonia.Controls;

namespace Axiom.Ui;

internal sealed record WorkbenchCommandBinding(Control Control, WorkbenchCommand Command, object? AvailableTip);
