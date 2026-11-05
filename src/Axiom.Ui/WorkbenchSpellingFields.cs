using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;

namespace Axiom.Ui;

public sealed class WorkbenchSpellingFields : StackPanel
{
    public CheckBox EnabledField { get; }
    public TextBox PersonalWordsField { get; }

    public WorkbenchSpellingFields(bool enabled, string personalDictionary)
    {
        Spacing = 10;
        EnabledField = new CheckBox { Content = "Offline English (US) spell-check", IsChecked = enabled };
        PersonalWordsField = new TextBox
                             {
                                 Text            = personalDictionary
                               , AcceptsReturn   = true
                               , Height          = 80
                               , TextWrapping    = TextWrapping.Wrap
                               , PlaceholderText = "One personal dictionary word per line"
                             };
        AutomationProperties.SetName(EnabledField, "Offline English (US) spell-check");
        AutomationProperties.SetName(PersonalWordsField, "Personal dictionary words, one per line");
        Children.Add(EnabledField);
        Children.Add(new TextBlock { Text = "Personal dictionary (up to 1,000 words; remove a line to remove a word)", TextWrapping = TextWrapping.Wrap });
        Children.Add(PersonalWordsField);
    }

    public string ReadPersonalDictionary()
    {
        return string.Join('\n', (PersonalWordsField.Text ?? "").Replace("\r", "", StringComparison.Ordinal)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase));
    }
}
