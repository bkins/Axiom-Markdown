namespace Axiom.Ui;

public sealed record WorkbenchCommandAvailability(bool Enabled, string? Reason = null)
{
    public static WorkbenchCommandAvailability Available { get; } = new(true);
}
