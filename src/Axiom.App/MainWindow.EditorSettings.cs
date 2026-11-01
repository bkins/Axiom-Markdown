using Avalonia.Controls;
using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private async Task ShowEditorSettingsAsync()
    {
        var current = _preferences;
        var appearance = new WorkbenchAppearanceValues(current.Appearance.ToString(), current.MenuStyle.ToString(), (decimal)current.FontSize, current.WordWrap, current.CompactTitleBar);
        var window = new WorkbenchSettingsWindow("Axiom Markdown — Settings", appearance, 10, 32)
                     {
                         Width                 = 440
                       , Height                = 570
                       , MinHeight             = 500
                       , RequestedThemeVariant = RequestedThemeVariant
                     };
        window.ApplyButton.IsDefault = true;
        window.AddHelp(() => _ = ShowHelpAsync("settings", window));
        var navigator = new CheckBox { Content = "Show file navigator", IsChecked = current.ShowFileNavigator };
        var outline = new CheckBox { Content = "Show document outline", IsChecked = current.ShowOutline };
        window.Body.Children.Add(navigator);
        window.Body.Children.Add(outline);
        window.ConfigureToolbar(ToolbarCommands
                               , MarkdownPreferences.DefaultToolbarCommands
                               , new WorkbenchToolbarSettings(current.ToolbarCommands, current.ToolbarOnSide ? WorkbenchToolbarPlacement.Side : WorkbenchToolbarPlacement.Top));
        window.ApplySelection = values => current with
                                          {
                                              Appearance        = Enum.Parse<AppearancePreference>(values.Theme)
                                            , MenuStyle         = Enum.Parse<MenuStyle>(values.MenuStyle)
                                            , FontSize          = (double)values.FontSize
                                            , WordWrap          = values.WordWrap
                                            , CompactTitleBar   = values.CompactTitleBar
                                            , ShowFileNavigator = navigator.IsChecked == true
                                            , ShowOutline       = outline.IsChecked == true
                                            , ToolbarCommands   = window.ToolbarSettings!.Commands
                                            , ToolbarOnSide     = window.ToolbarSettings.Placement == WorkbenchToolbarPlacement.Side
                                          };
        var choice = await window.ShowDialog<MarkdownPreferences?>(this);
        if (choice is not null)
        {
            _preferences = choice;
            ApplyPreferences();
        }
    }
}
