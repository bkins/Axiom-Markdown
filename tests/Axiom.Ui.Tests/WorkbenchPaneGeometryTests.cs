using Avalonia.Controls;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchPaneGeometryTests
{
    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void InvalidGeometryUsesFiniteUsableDefaults(double value)
    {
        Assert.InRange(WorkbenchPaneGeometry.SidebarWidth(value, value), 180, 480);
        Assert.InRange(WorkbenchPaneGeometry.ToolWidth(value, value, value), 260, 480);
        Assert.Equal(0.5, WorkbenchPaneGeometry.SplitFraction(value, value));
    }

    [Fact]
    public void HiddenModesDoNotLoseTheChosenEditorFraction()
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,5,*") };
        WorkbenchPaneGeometry.ApplyEditorSplit(grid, true, true, 0.68);
        Assert.Equal(0.68, grid.ColumnDefinitions[0].Width.Value);
        WorkbenchPaneGeometry.ApplyEditorSplit(grid, false, true, 0.68);
        Assert.Equal(0, grid.ColumnDefinitions[0].Width.Value);
        Assert.Equal(0, grid.ColumnDefinitions[1].Width.Value);
        WorkbenchPaneGeometry.ApplyEditorSplit(grid, true, false, 0.68);
        Assert.Equal(0, grid.ColumnDefinitions[2].Width.Value);
        WorkbenchPaneGeometry.ApplyEditorSplit(grid, true, true, 0.68);
        Assert.Equal(0.68, grid.ColumnDefinitions[0].Width.Value);
        Assert.Equal(0.32, grid.ColumnDefinitions[2].Width.Value, 10);
    }

    [Fact]
    public void ColumnSnapshotsRetainConstraintsWithoutAliasingTheActiveColumns()
    {
        var original = new ColumnDefinitions("2*,5,3*");
        original[0].MinWidth = 40;
        original[0].MaxWidth = 1000;
        var snapshot = WorkbenchPaneGeometry.CopyColumns(original);
        Assert.Equal(original[0].Width, snapshot[0].Width);
        Assert.Equal(40, snapshot[0].MinWidth);
        Assert.Equal(1000, snapshot[0].MaxWidth);
        snapshot[0].MinWidth = 80;
        Assert.Equal(40, original[0].MinWidth);
        Assert.NotSame(original[0], snapshot[0]);
    }

    [Fact]
    public void SplitCaptureRetainsFallbackForHiddenPanesAndClampsExtremeFractions()
    {
        Assert.Equal(0.67, WorkbenchPaneGeometry.SplitFraction(0, 400, 0.67));
        Assert.Equal(0.15, WorkbenchPaneGeometry.SplitFraction(1, 999));
        Assert.Equal(0.85, WorkbenchPaneGeometry.SplitFraction(999, 1));
    }
}
