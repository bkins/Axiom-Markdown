using Avalonia.Automation;
using Avalonia.Controls;

namespace Axiom.Ui;

public sealed class WorkbenchAppearanceFields : StackPanel
{
    public ComboBox ThemeSelector { get; } = new() { ItemsSource = new[] { "System", "Light", "Dark" } };
    public ComboBox MenuStyle { get; } = new() { ItemsSource = new[] { "Quiet", "Rounded" } };
    public NumericUpDown FontSize { get; } = new() { Increment = 1 };
    public CheckBox WordWrap { get; } = new() { Content = "Wrap long editor lines" };
    public CheckBox CompactTitleBar { get; } = new() { Content = "Compact title bar (Windows); turn off for standard system title bar" };

    public WorkbenchAppearanceFields(WorkbenchAppearanceValues values, decimal minimumFontSize, decimal maximumFontSize)
    {
        Spacing                    = 10;
        ThemeSelector.SelectedItem         = values.Theme;
        MenuStyle.SelectedItem     = values.MenuStyle;
        FontSize.Minimum           = minimumFontSize;
        FontSize.Maximum           = maximumFontSize;
        FontSize.Value             = values.FontSize;
        WordWrap.IsChecked         = values.WordWrap;
        CompactTitleBar.IsChecked  = values.CompactTitleBar;
        AutomationProperties.SetName(ThemeSelector, "Application appearance");
        AutomationProperties.SetName(MenuStyle, "Menu style: Quiet or Rounded");
        AutomationProperties.SetName(FontSize, $"Editor font size from {minimumFontSize} to {maximumFontSize}");
        Children.Add(new TextBlock { Text = "Application appearance" });
        Children.Add(ThemeSelector);
        Children.Add(new TextBlock { Text = "Menu style" });
        Children.Add(MenuStyle);
        Children.Add(new TextBlock { Text = $"Font size ({minimumFontSize}–{maximumFontSize})" });
        Children.Add(FontSize);
        Children.Add(WordWrap);
        Children.Add(CompactTitleBar);
    }

    public WorkbenchAppearanceValues Read()
    {
        if (ThemeSelector.SelectedItem is not string theme || !new[] { "System", "Light", "Dark" }.Contains(theme, StringComparer.Ordinal))
        {
            throw new ArgumentException("Choose a supported application appearance.");
        }
        if (MenuStyle.SelectedItem is not string menuStyle || !new[] { "Quiet", "Rounded" }.Contains(menuStyle, StringComparer.Ordinal))
        {
            throw new ArgumentException("Choose a supported menu style.");
        }
        if (FontSize.Value is not { } size || size < FontSize.Minimum || size > FontSize.Maximum)
        {
            throw new ArgumentException("Choose a font size within the displayed range.");
        }
        return new WorkbenchAppearanceValues(theme, menuStyle, size, WordWrap.IsChecked == true, CompactTitleBar.IsChecked == true);
    }
}
