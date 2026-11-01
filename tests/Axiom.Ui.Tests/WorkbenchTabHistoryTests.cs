using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchTabHistoryTests
{
    [Fact]
    public void HeldControlFreezesRecentOrderWrapsAndReversesUntilRelease()
    {
        var first = new object();
        var second = new object();
        var third = new object();
        object[] open = [first, second, third];
        var history = new WorkbenchTabHistory<object>();
        history.Remember(first, open);
        history.Remember(second, open);
        history.Remember(third, open);
        history.Remember(first, open);
        Assert.Same(third, history.Step(first, open, 1));
        Assert.Same(second, history.Step(third, open, 1));
        Assert.Same(first, history.Step(second, open, 1));
        Assert.Same(third, history.Step(first, open, 1));
        Assert.Same(first, history.Step(third, open, -1));
        history.End(first, open);
        Assert.False(history.IsCycling);
        Assert.Same(third, history.Step(first, open, 1));
        history.End(third, open);
        Assert.Same(first, history.Step(third, open, 1));
    }

    [Fact]
    public void ClosedTargetsAreSkippedAndTabsWithEqualValuesKeepDistinctIdentities()
    {
        var first = new string('x', 1);
        var second = new string('x', 1);
        var third = new string('y', 1);
        string[] open = [first, second, third];
        var history = new WorkbenchTabHistory<string>();
        history.Remember(second, open);
        history.Remember(first, open);
        Assert.Same(second, history.Step(first, open, 1));
        Assert.Same(third, history.Step(second, [first, third], 1));
        Assert.Same(first, history.Step(third, [first, third], 1));
        history.Clear();
        Assert.Null(history.Step(first, [first], 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => history.Step(first, open, 0));
    }
}
