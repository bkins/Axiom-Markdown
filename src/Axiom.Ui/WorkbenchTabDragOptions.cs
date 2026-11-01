namespace Axiom.Ui;

public sealed record WorkbenchTabDragOptions<TTab>(Func<bool>                                  CanChange
                                                 , Func<TTab, bool>                            IsOpen
                                                 , Func<TTab, object?>                         CaptureContext
                                                 , Func<TTab, TTab, Task>                       Reorder
                                                 , Action<Exception>                           ReportFailure
                                                 , Action<WorkbenchTabDragSession<TTab>?>?     SessionChanged = null) where TTab : class;
