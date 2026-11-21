using System.Text.Json;
using Axiom.Core;

namespace Axiom.Infrastructure;

public sealed record MarkdownPreferences(AppearancePreference Appearance = AppearancePreference.System
                                       , bool                 WordWrap = true
                                       , double               FontSize = 15)
{
    public const string DefaultToolbarCommands = "folder.open,navigation.back,navigation.forward,application.settings,document.new,document.open,document.save,editor.insertImage,editor.pasteImage,view.reading,view.scrollSync,view.previewAtCaret";

    public string ToolbarCommands { get; init; } = DefaultToolbarCommands;
    public bool ToolbarOnSide { get; init; }
    public bool CompactTitleBar { get; init; } = true;
    public bool ShowWorkspaceActions { get; init; }
    public bool CompactWorkbench { get; init; }
    public MenuStyle MenuStyle { get; init; } = MenuStyle.Quiet;
    public bool ShowFileNavigator { get; init; } = true;
    public bool ShowOutline { get; init; }
    public bool HighlightCurrentLine { get; init; } = true;
    public bool ShowNonPrintingCharacters { get; init; }
    public int TabWidth { get; init; } = 4;
    public bool ShowPreviewNavigation { get; init; } = true;
    public bool ShowPreviewLineNumbers { get; init; }
    public bool PreserveLineBreaks { get; init; } = true;
    public bool SpellCheck { get; init; } = true;
    public string PersonalDictionary { get; init; } = string.Empty;

    [System.Text.Json.Serialization.JsonIgnore]
    public string[] PersonalWords => PersonalDictionary.Split('\n', StringSplitOptions.RemoveEmptyEntries);
}
