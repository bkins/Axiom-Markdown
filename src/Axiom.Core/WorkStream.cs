namespace Axiom.Core;

public sealed record WorkStream(Guid     Id
                              , string   Name
                              , string[] References
                              , string?  SelectedReference);
