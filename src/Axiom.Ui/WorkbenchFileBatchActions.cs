namespace Axiom.Ui;

public static class WorkbenchFileBatchActions
{
    public static IReadOnlyList<WorkbenchBatchAction> All { get; } =
    [
        new("Open")
      , new("Move")
      , new("Recycle")
      , new("Rename")
      , new("Export")
    ];
}
