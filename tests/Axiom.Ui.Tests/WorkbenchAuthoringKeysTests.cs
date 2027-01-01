using Avalonia.Input;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchAuthoringKeysTests
{
    [Theory]
    [InlineData(Key.Enter, KeyModifiers.None, WorkbenchAuthoringGesture.ContinueList)]
    [InlineData(Key.Tab, KeyModifiers.None, WorkbenchAuthoringGesture.IndentList)]
    [InlineData(Key.Tab, KeyModifiers.Shift, WorkbenchAuthoringGesture.OutdentList)]
    [InlineData(Key.Delete, KeyModifiers.None, WorkbenchAuthoringGesture.DeleteListItems)]
    [InlineData(Key.Back, KeyModifiers.None, WorkbenchAuthoringGesture.DeleteListItems)]
    [InlineData(Key.Enter, KeyModifiers.Shift, WorkbenchAuthoringGesture.HardBreak)]
    public void EditorGesturesHaveOneSharedMeaning(Key key, KeyModifiers modifiers, WorkbenchAuthoringGesture expected)
    {
        Assert.Equal(expected, WorkbenchAuthoringKeys.Resolve(key, modifiers, true));
        Assert.Null(WorkbenchAuthoringKeys.Resolve(key, modifiers, false));
    }

    [Theory]
    [InlineData(Key.Tab, KeyModifiers.Control)]
    [InlineData(Key.Tab, KeyModifiers.Control | KeyModifiers.Shift)]
    [InlineData(Key.Enter, KeyModifiers.Alt)]
    [InlineData(Key.Enter, KeyModifiers.Control)]
    [InlineData(Key.Delete, KeyModifiers.Shift)]
    [InlineData(Key.B, KeyModifiers.Control)]
    public void NavigationAndOtherKeysRemainWithTheirExistingOwners(Key key, KeyModifiers modifiers)
    {
        Assert.Null(WorkbenchAuthoringKeys.Resolve(key, modifiers, true));
    }
}
