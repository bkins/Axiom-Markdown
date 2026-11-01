namespace Axiom.Ui;

public sealed record WorkbenchToolAction(string                                 Id
                                       , string                                 Title
                                       , string                                 Glyph
                                       , Func<Task>                             Activate
                                       , Func<WorkbenchCommandAvailability>     Availability
                                       , bool                                   SeparatorBefore = false);
