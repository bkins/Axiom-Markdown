using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchLocationHistoryTests
{
    [Fact]
    public void BackAndForwardRetainDepartureOrderAndBranchingClearsForward()
    {
        var history = new WorkbenchLocationHistory<string>();
        Assert.False(history.CanNavigate(false));
        Assert.False(history.TryTakeNext(true, out _));
        history.RecordDeparture("first");
        history.RecordDeparture("second");
        Assert.True(history.TryTakeNext(false, out var previous));
        Assert.Equal("second", previous);
        history.RecordReturn(false, "third");
        Assert.True(history.TryTakeNext(true, out var next));
        Assert.Equal("third", next);
        history.RecordReturn(true, "second");
        Assert.True(history.TryTakeNext(false, out previous));
        Assert.Equal("second", previous);
        history.RecordReturn(false, "third");
        history.RecordDeparture("branch");
        Assert.False(history.CanNavigate(true));
        Assert.True(history.TryTakeNext(false, out previous));
        Assert.Equal("branch", previous);
    }

    [Fact]
    public void SkippedTargetsDoNotCreateReturnsAndNullDeparturesStillClearForward()
    {
        var history = new WorkbenchLocationHistory<string>();
        history.RecordDeparture("available");
        history.RecordDeparture("missing");
        Assert.True(history.TryTakeNext(false, out var skipped));
        Assert.Equal("missing", skipped);
        Assert.False(history.CanNavigate(true));
        Assert.True(history.TryTakeNext(false, out var target));
        Assert.Equal("available", target);
        history.RecordReturn(false, "current");
        history.RecordDeparture(null);
        Assert.False(history.CanNavigate(true));
        history.RecordReturn(true, null);
        Assert.False(history.CanNavigate(false));
    }

    [Fact]
    public void HostOwnedCollectionsRemainTheSameHistoryAndClearTogether()
    {
        var back = new List<string> { "host contribution" };
        var forward = new List<string>();
        var history = new WorkbenchLocationHistory<string>(back, forward);
        Assert.True(history.TryTakeNext(false, out var target));
        Assert.Equal("host contribution", target);
        history.RecordReturn(false, "return");
        Assert.Equal("return", Assert.Single(forward));
        back.Add("another host contribution");
        history.Clear();
        Assert.Empty(back);
        Assert.Empty(forward);
        Assert.Throws<ArgumentException>(() => new WorkbenchLocationHistory<string>(back, back));
    }
}
