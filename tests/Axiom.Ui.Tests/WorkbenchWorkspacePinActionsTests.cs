using Axiom.Ui;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchWorkspacePinActionsTests
{
    [Fact]
    public void PinCommandUsesTheSharedIdAndChangesItsActionLabel()
    {
        Assert.Equal("workspace.pinItem", WorkbenchWorkspacePinActions.ToggleCommandId);
        Assert.Equal("Pin", WorkbenchWorkspacePinActions.GetToggleTitle(false));
        Assert.Equal("Unpin", WorkbenchWorkspacePinActions.GetToggleTitle(true));
    }
}
