using Avalonia.Controls;
using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private async Task ShowEditorSettingsAsync()
    {
        ExitFocusedView();
        var current = _preferences;
        var appearance = new WorkbenchAppearanceValues(current.Appearance.ToString(), current.MenuStyle.ToString(), (decimal)current.FontSize, current.WordWrap, current.CompactTitleBar);
        var window = new WorkbenchSettingsWindow("Axiom Markdown — Settings", appearance)
                     {
                         Width                 = 440
                       , Height                = 570
                       , MinHeight             = 500
                       , RequestedThemeVariant = RequestedThemeVariant
                     };
        window.ConfigureEditor(new WorkbenchEditorValues(current.HighlightCurrentLine, current.ShowNonPrintingCharacters, current.TabWidth));
        window.ConfigurePreview(new WorkbenchPreviewValues(current.ShowPreviewNavigation, current.ShowPreviewLineNumbers, current.PreserveLineBreaks));
        window.ConfigureDensity(current.CompactWorkbench);
        var spelling = new WorkbenchSpellingFields(current.SpellCheck, current.PersonalDictionary);
        window.Body.Children.Add(spelling);
        var defaults = new MarkdownPreferences();
        window.ConfigureEditorReset((decimal)defaults.FontSize, defaults.WordWrap
                                  , new WorkbenchEditorValues(defaults.HighlightCurrentLine, defaults.ShowNonPrintingCharacters, defaults.TabWidth)
                                  , resetHostEditor: () => spelling.EnabledField.IsChecked = defaults.SpellCheck
                                  , previewValues: new WorkbenchPreviewValues(defaults.ShowPreviewNavigation, defaults.ShowPreviewLineNumbers, defaults.PreserveLineBreaks));
        window.ApplyButton.IsDefault = true;
        window.AddHelp(() => _ = ShowHelpAsync("settings", window));
        var navigator = new CheckBox { Content = "Show file navigator", IsChecked = current.ShowFileNavigator };
        var outline = new CheckBox { Content = "Show document outline", IsChecked = current.ShowOutline };
        window.Body.Children.Add(navigator);
        window.Body.Children.Add(outline);
        window.ConfigureToolbar(ToolbarCommands
                               , MarkdownPreferences.DefaultToolbarCommands
                               , new WorkbenchToolbarSettings(current.ToolbarCommands, current.ToolbarOnSide ? WorkbenchToolbarPlacement.Side : WorkbenchToolbarPlacement.Top)
                               , _sharedCommands);
        window.ApplySelection = values =>
        {
            var editor = window.EditorFields!.Read();
            var preview = window.PreviewFields!.Read();
            var choice = current with
                   {
                       Appearance                = Enum.Parse<AppearancePreference>(values.Theme)
                     , MenuStyle                 = Enum.Parse<MenuStyle>(values.MenuStyle)
                     , FontSize                  = (double)values.FontSize
                     , HighlightCurrentLine      = editor.HighlightCurrentLine
                     , ShowNonPrintingCharacters = editor.ShowNonPrintingCharacters
                     , TabWidth                  = editor.TabWidth
                     , ShowPreviewNavigation     = preview.ShowNavigation
                     , ShowPreviewLineNumbers    = preview.ShowLineNumbers
                     , PreserveLineBreaks        = preview.PreserveLineBreaks
                     , WordWrap                  = values.WordWrap
                     , CompactTitleBar           = values.CompactTitleBar
                     , CompactWorkbench          = window.DensityField!.IsChecked == true
                     , ShowFileNavigator         = navigator.IsChecked == true
                     , ShowOutline               = outline.IsChecked == true
                     , ToolbarCommands           = window.ToolbarSettings!.Commands
                     , ToolbarOnSide             = window.ToolbarSettings.Placement == WorkbenchToolbarPlacement.Side
                     , SpellCheck                = spelling.EnabledField.IsChecked == true
                     , PersonalDictionary        = spelling.ReadPersonalDictionary()
                   };
            EditorPreferencesStore.ValidateDictionary(choice);
            return choice;
        };
        var choice = await window.ShowDialog<MarkdownPreferences?>(this);
        if (choice is not null)
        {
            if (choice.ShowOutline && !current.ShowOutline)
            {
                _contentSearchShown = false;
                _helpHost.IsVisible = false;
            }
            _preferences = choice;
            ApplyPreferences();
            PersistPaneLayout();
        }
    }
}
