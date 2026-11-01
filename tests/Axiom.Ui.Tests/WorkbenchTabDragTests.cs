using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchTabDragTests
{
    [Fact]
    public void ForeignExpiredAndClosedTargetsCannotReuseAnOwnedDrag()
    {
        var source = new object();
        var target = new object();
        var open = new List<object> { source, target };
        var state = new WorkbenchTabDragState<object>();
        var session = state.Begin(source, "captured folder");
        Assert.True(state.CanDrop(session.Token, target, true, open.Contains));
        Assert.False(state.CanDrop("foreign", target, true, open.Contains));
        Assert.False(state.CanDrop(session.Token, target, false, open.Contains));
        open.Remove(source);
        Assert.False(state.CanDrop(session.Token, target, true, open.Contains));
        open.Add(source);
        open.Remove(target);
        Assert.False(state.CanDrop(session.Token, target, true, open.Contains));
        open.Add(target);
        var next = state.Begin(source, null);
        Assert.NotEqual(session.Token, next.Token);
        Assert.False(state.CanDrop(session.Token, target, true, open.Contains));
        state.End();
        Assert.False(state.CanDrop(next.Token, target, true, open.Contains));
        Assert.Equal("captured folder", session.Context);
    }
}
