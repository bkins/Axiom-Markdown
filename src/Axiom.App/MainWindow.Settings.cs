using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;
using AvaloniaEdit;
using AvaloniaEdit.Highlighting;
using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private void ApplyPreferences(bool save = true)
    {
        _appearance             = _preferences.Appearance;
        RequestedThemeVariant   = WorkbenchAppearance.RequestedVariant(_appearance.ToString());
        var palette             = WorkbenchAppearance.Resolve(_appearance.ToString(), ActualThemeVariant);
        Background              = palette.Page;
        Foreground              = palette.Text;
        _folderFiles.Foreground = Foreground;
        ApplyShellLayout();
        ApplyToolbarPreferences();
        ApplyShellColors(palette);
        foreach (var tab in Documents)
        {
            WorkbenchEditorAppearance.Apply(tab.Editor, _preferences.FontSize, _preferences.WordWrap
                                          , new WorkbenchEditorValues(_preferences.HighlightCurrentLine, _preferences.ShowNonPrintingCharacters, _preferences.TabWidth));
            ApplyEditorColors(tab.Editor);
            tab.CodeColorizer.Dark = palette.IsDark;
            tab.Editor.TextArea.TextView.Redraw();
            ScheduleSpelling(tab);
        }

        if (save)
        {
            new EditorPreferencesStore(_paths.Root).Save(_preferences);
        }

        RefreshFileActionRow();
        ApplyFocusedViewLayout();
        RenderPreview();
    }

    private void ApplyEditorColors(TextEditor editor)
    {
        var palette = WorkbenchAppearance.Resolve(_appearance.ToString(), ActualThemeVariant);
        editor.Background         = palette.Page;
        editor.Foreground         = palette.Text;
        editor.SyntaxHighlighting = MarkdownHighlighting.Create(palette.IsDark);
    }

    private void ApplyShellColors(WorkbenchPalette palette)
    {
        _fileActionRow.Background      = palette.Surface;
        _fileActionRow.BorderBrush     = palette.Border;
        _commandBar.Background         = palette.Surface;
        _sideCommandHost.Background    = palette.Surface;
        _commandBar.BorderBrush        = palette.Border;
        _statusBar.ApplyPalette(palette);
        _sidebar.BorderBrush           = palette.Border;
        _folderFiles.Background        = palette.Page;
        _outlineHost.Background        = palette.Surface;
        _outlineHost.BorderBrush       = palette.Border;
        _helpHost.Background           = palette.Surface;
        _contentSearchHost.Background  = palette.Surface;
        _contentSearchHost.BorderBrush = palette.Border;
        _helpPanel?.SetAppearance(_appearance);
        _outline.Background            = palette.Surface;
        _toolRail.Background           = palette.Surface;
        _toolRail.BorderBrush          = palette.Border;
        _noticeBar.Background          = palette.WarningPage;
        _notice.Foreground             = palette.WarningText;
        foreach (var splitter in _splitters)
        {
            splitter.Background = palette.Border;
        }
    }

    private async Task FeatureSettingsAsync()
    {
        var controls = new StackPanel
                       {
                           Margin  = new Thickness(18)
                         , Spacing = 10
                       };
        controls.Children.Add(new TextBlock
                              {
                                  Text         = "Feature controls — organization policy takes precedence"
                                , FontWeight   = FontWeight.Bold
                                , TextWrapping = TextWrapping.Wrap
                              });
        foreach (var feature in Enum.GetValues<OptionalFeature>())
        {
            var decision = _policy.Evaluate(feature);
            var toggle = new CheckBox
                         {
                             Content   = feature + " — " + decision.Reason
                           , IsChecked = decision.Allowed
                           , IsEnabled = !decision.Reason.Contains("organization policy"
                                                                 , StringComparison.OrdinalIgnoreCase) || decision.Allowed
                         };
            toggle.IsCheckedChanged += (_, _) =>
            {
                _policy.SetPreference(feature, toggle.IsChecked == true);
                toggle.Content = feature + " — " + _policy.Evaluate(feature).Reason;
            };
            controls.Children.Add(toggle);
        }

        controls.Children.Add(new TextBlock
                              {
                                  Text         = "Remote images always require separate document-session approval. Disabling a feature blocks its operations; its code remains in this edition. Policy: HKLM\\SOFTWARE\\AxiomMarkdown\\Policy (64-bit)."
                                , TextWrapping = TextWrapping.Wrap
                              });
        var window = new Window
                     {
                         Title                 = "Axiom Markdown — Feature controls"
                       , Width                 = 640
                       , Height                = 490
                       , WindowStartupLocation = WindowStartupLocation.CenterOwner
                       , Content               = new ScrollViewer { Content = controls }
                     };
        await window.ShowDialog(this);
        await ProtectAndCheckPolicyAsync();
        RenderPreview();
    }
}
