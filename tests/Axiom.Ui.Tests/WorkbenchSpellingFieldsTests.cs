using Avalonia.Automation;
using Avalonia.Headless.XUnit;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchSpellingFieldsTests
{
    [AvaloniaFact]
    public void FieldsPreserveSelectionAndNormalizePersonalWords()
    {
        var fields = new WorkbenchSpellingFields(true, "Axiom\ncustom");
        Assert.True(fields.EnabledField.IsChecked);
        Assert.Equal("Personal dictionary words, one per line", AutomationProperties.GetName(fields.PersonalWordsField));
        fields.PersonalWordsField.Text = " Axiom \r\ncustom\nAXIOM\n";
        Assert.Equal("Axiom\ncustom", fields.ReadPersonalDictionary());
        fields.EnabledField.IsChecked = false;
        Assert.False(fields.EnabledField.IsChecked);
    }
}
