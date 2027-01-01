namespace Axiom.Ui;

public static class WorkbenchFileTransferActions
{
    public static WorkbenchFileAction Copy { get; } = new("workspace.copyFile", "Copy saved item");
    public static WorkbenchFileAction Paste { get; } = new("workspace.pasteFile", "Paste saved item…");
    public static WorkbenchFileAction CopyPath { get; } = new("workspace.copyPath", "Copy path");
    public static WorkbenchFileAction Reveal { get; } = new("workspace.showInExplorer", "Show in File Explorer");
}
