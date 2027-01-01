using System.Text.Json;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchPreviewLocationTests
{
    [Fact]
    public void LocationTokensAreQuotedAsData()
    {
        const string token = "foreign'\"); window.unexpected = true; //";
        var script = WorkbenchPreviewLocation.ScrollToSource(token, 123);
        Assert.Contains(JsonSerializer.Serialize(token), script);
        Assert.DoesNotContain("!== 'foreign'", script);
    }

    [Fact]
    public void InvalidSourceOffsetsAreRejectedBeforeScriptExecution()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => WorkbenchPreviewLocation.ScrollToSource("fixture", -1));
        Assert.Throws<ArgumentNullException>(() => WorkbenchPreviewLocation.ScrollToSource(null!, 0));
    }
}
