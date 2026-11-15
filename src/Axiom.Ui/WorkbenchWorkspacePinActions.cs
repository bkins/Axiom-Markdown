namespace Axiom.Ui;

public static class WorkbenchWorkspacePinActions
{
    public const string ToggleCommandId = "workspace.pinItem";
    public const string ToggleCommandTitle = "Pin or unpin selected workspace file";

    public static string GetToggleTitle(bool isPinned)
    {
        return isPinned ? "Unpin" : "Pin";
    }
}
