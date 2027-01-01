namespace Axiom.Ui;

public sealed record WorkbenchCommand(string                              Id
                                    , string                              Title
                                    , Func<Task>                          Execute
                                    , Func<WorkbenchCommandAvailability>  Availability
                                    , string?                             RequiredCapability = null
                                    , Func<string?>?                      Shortcut = null);
