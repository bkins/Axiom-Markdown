using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchPreviewTaskRequestTests
{
    [Theory]
    [InlineData("axiom-task://toggle/token/17/0", true, 17, false)]
    [InlineData("axiom-task://toggle/token/17/1", true, 17, true)]
    [InlineData("axiom-task://other/token/17/0", false, 0, false)]
    [InlineData("axiom-task://toggle/old/17/0", false, 0, false)]
    [InlineData("axiom-task://toggle/token/-1/0", false, 0, false)]
    [InlineData("axiom-task://toggle/token/17/2", false, 0, false)]
    [InlineData("axiom-task://toggle/token/17/0?extra=1", false, 0, false)]
    [InlineData("axiom-task://toggle/token/17/0#extra", false, 0, false)]
    public void AcceptsOnlyTheCurrentWellFormedTaskRequest(string address, bool accepted, int expectedOffset, bool expectedChecked)
    {
        var result = WorkbenchPreviewTaskRequest.TryParse(new Uri(address), "token", out var offset, out var wasChecked);
        Assert.Equal(accepted, result);
        if (!accepted) return;
        Assert.Equal(expectedOffset, offset);
        Assert.Equal(expectedChecked, wasChecked);
    }
}
