using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchHeadingTreeTests
{
    [Fact]
    public void MissingLevelsNestUnderTheNearestLowerHeadingWithoutInventedParents()
    {
        var children = new Dictionary<(int Level, string Text), List<(int Level, string Text)>>();
        var entries = new[] { (1, "first"), (3, "deep"), (6, "six"), (2, "second"), (2, "second"), (1, "last") };
        var tree = WorkbenchHeadingTree.Build(entries, entry => entry.Item1, entry => entry, (parent, child) =>
        {
            if (!children.TryGetValue(parent, out var descendants)) children[parent] = descendants = [];
            descendants.Add(child);
        });
        Assert.Equal(new[] { (1, "first"), (1, "last") }, tree);
        Assert.Equal(new[] { (3, "deep"), (2, "second"), (2, "second") }, children[(1, "first")]);
        Assert.Equal(new[] { (6, "six") }, children[(3, "deep")]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public void InvalidHeadingLevelsAreRejected(int level)
    {
        Assert.Throws<ArgumentException>(() => WorkbenchHeadingTree.Build(new[] { level }, entry => entry, entry => entry, (_, _) => { }));
    }
}
