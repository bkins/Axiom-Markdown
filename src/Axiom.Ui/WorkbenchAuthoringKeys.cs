using Avalonia.Input;

namespace Axiom.Ui;

public static class WorkbenchAuthoringKeys
{
    public static WorkbenchAuthoringGesture? Resolve(Key          key
                                                   , KeyModifiers modifiers
                                                   , bool         editorIsTarget)
    {
        if (!editorIsTarget) return null;
        return (key, modifiers) switch
        {
            (Key.Enter, KeyModifiers.None)  => WorkbenchAuthoringGesture.ContinueList
          , (Key.Tab, KeyModifiers.None)    => WorkbenchAuthoringGesture.IndentList
          , (Key.Tab, KeyModifiers.Shift)   => WorkbenchAuthoringGesture.OutdentList
          , (Key.Delete or Key.Back, KeyModifiers.None) => WorkbenchAuthoringGesture.DeleteListItems
          , (Key.Enter, KeyModifiers.Shift) => WorkbenchAuthoringGesture.HardBreak
          , _                              => null
        };
    }
}
