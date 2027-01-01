using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchPreviewSettingsTests
{
    [AvaloniaFact]
    public void HiddenNavigationRetainsTheLineLabelPreferenceForLater()
    {
        var fields = new WorkbenchPreviewFields(new(false, true, false));
        Assert.False(fields.LineNumbers.IsEnabled);
        Assert.Equal(new WorkbenchPreviewValues(false, true, false), fields.Read());
        fields.Navigation.IsChecked = true;
        Assert.True(fields.LineNumbers.IsEnabled);
        Assert.True(fields.LineNumbers.IsChecked);
    }

    [AvaloniaFact]
    public async Task ResetStagesPreviewDefaultsWhileCancelDoesNotApplyThem()
    {
        var owner = new Window();
        owner.Show();
        try
        {
            var window = new WorkbenchSettingsWindow("Settings", new("Dark", "Rounded", 22, false, true));
            window.ConfigurePreview(new(false, true, false));
            window.ConfigureEditorReset(15, true, new(true, false, 4), previewValues: new(true, false, true));
            var applied = false;
            window.ApplySelection = _ => applied = true;
            var result = window.ShowDialog<object?>(owner);
            window.GetLogicalDescendants().OfType<Button>().Single(button => Equals(button.Content, "Reset editor defaults"))
                  .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(new WorkbenchPreviewValues(true, false, true), window.PreviewFields!.Read());
            Assert.Equal("Dark", window.Fields.ThemeSelector.SelectedItem);
            window.GetLogicalDescendants().OfType<Button>().Single(button => Equals(button.Content, "Cancel"))
                  .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Null(await result);
            Assert.False(applied);
        }
        finally
        {
            owner.Close();
        }
    }
}
