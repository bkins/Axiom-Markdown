using Avalonia.Controls;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchDocumentViewModeTests
{
    [Theory]
    [InlineData(WorkbenchDocumentViewMode.Split, 0.68, 0.32)]
    [InlineData(WorkbenchDocumentViewMode.EditorOnly, 1, 0)]
    [InlineData(WorkbenchDocumentViewMode.PreviewOnly, 0, 1)]
    public void ApplyDocumentViewUsesTheSharedModeVisibilityAndRetainsSplitFraction(WorkbenchDocumentViewMode mode
                                                                                  , double                    expectedEditorWidth
                                                                                  , double                    expectedPreviewWidth)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,5,*") };

        WorkbenchPaneGeometry.ApplyDocumentView(grid, mode, 0.68);

        Assert.Equal(expectedEditorWidth, grid.ColumnDefinitions[0].Width.Value, 10);
        Assert.Equal(expectedPreviewWidth, grid.ColumnDefinitions[2].Width.Value, 10);
        Assert.Equal(mode == WorkbenchDocumentViewMode.Split ? 5 : 0, grid.ColumnDefinitions[1].Width.Value);
    }
}
