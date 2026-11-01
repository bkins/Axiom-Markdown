using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchShortcutTests
{
    [Theory]
    [InlineData("Alt+Left")]
    [InlineData("Alt+Right")]
    public void LocationNavigationDefaultsRemainFixedAndRouteWithoutTextInput(string gesture)
    {
        var fields = new[] { new WorkbenchShortcutField("navigation", "Navigate", gesture, gesture, true) };
        Assert.Equal(gesture, WorkbenchShortcutRules.Resolve(fields, new Dictionary<string, string?>())["navigation"]);
        var input = new Avalonia.Input.KeyEventArgs
                    {
                        Key          = gesture.EndsWith("Left", StringComparison.Ordinal) ? Avalonia.Input.Key.Left : Avalonia.Input.Key.Right
                      , KeyModifiers = Avalonia.Input.KeyModifiers.Alt
                    };
        Assert.Equal("navigation", WorkbenchShortcutRouter.Find(WorkbenchShortcutRules.Resolve(fields, new Dictionary<string, string?>()), input));
        Assert.Throws<ArgumentException>(() => WorkbenchShortcutRules.Resolve(fields, new Dictionary<string, string?> { ["navigation"] = "Ctrl+J" }));
    }

    private static readonly WorkbenchShortcutField[] Fields =
    [
        new("save", "Save", "Ctrl+S", "Ctrl+J")
      , new("new", "New", "Ctrl+N", "Ctrl+N")
    ];

    [AvaloniaFact]
    public async Task ConflictRemainsOpenAndResetIsOnlyADraftUntilApply()
    {
        var owner = new Window();
        owner.Show();
        try
        {
            var dialog = new WorkbenchShortcutWindow(Fields)
                         {
                             ApplySelection = values => WorkbenchShortcutRules.Resolve(Fields, values)
                         };
            var result = dialog.ShowDialog<IReadOnlyDictionary<string, string?>?>(owner);
            dialog.Entries["save"].Text = "Ctrl+N";
            Click(dialog, "Apply");
            Assert.False(result.IsCompleted);
            Assert.Contains("conflicts", dialog.Validation.Text);
            Click(dialog, "Reset defaults");
            Assert.False(result.IsCompleted);
            Assert.Equal("Ctrl+S", dialog.Entries["save"].Text);
            Assert.Equal("Ctrl+J", Fields[0].CurrentGesture);
            Click(dialog, "Cancel");
            Assert.Null(await result);
            var apply = new WorkbenchShortcutWindow(Fields);
            var applied = apply.ShowDialog<IReadOnlyDictionary<string, string?>?>(owner);
            Click(apply, "Reset defaults");
            Click(apply, "Apply");
            Assert.Equal("Ctrl+S", (await applied)!["save"]);
        }
        finally
        {
            owner.Close();
        }
    }

    [Theory]
    [InlineData("Ctrl+X")]
    [InlineData("Ctrl+F")]
    [InlineData("Alt+F")]
    [InlineData("F10")]
    [InlineData("Ctrl+Alt+Q")]
    [InlineData("Q")]
    [InlineData("Ctrl+Ctrl+J")]
    public void ReservedOrMalformedBindingsCannotDisplaceEditingOrMenuAccess(string gesture)
    {
        Assert.Throws<ArgumentException>(() => WorkbenchShortcutRules.Resolve(Fields, new Dictionary<string, string?> { ["save"] = gesture }));
    }

    [Fact]
    public void ExistingOverridesSurviveNewDefaultsButNewInputMustResolveItsConflicts()
    {
        WorkbenchShortcutField[] fields = [new("save", "Save", "Ctrl+J", "Ctrl+J"), new("new", "New", "Ctrl+N", "Ctrl+N")];
        var overrides = new Dictionary<string, string?>
                        {
                            ["new"]     = " ctrl + j "
                          , ["retired"] = "Ctrl+Q"
                        };
        Assert.Throws<ArgumentException>(() => WorkbenchShortcutRules.Resolve(fields, overrides));
        var resolved = WorkbenchShortcutRules.Resolve(fields, overrides, preserveExistingOverrides: true);
        Assert.Equal("Ctrl+J", resolved["new"]);
        Assert.Null(resolved["save"]);
        Assert.False(resolved.ContainsKey("retired"));
        Assert.Equal("Ctrl+Shift+J", WorkbenchShortcutRules.Normalize(" shift + ctrl + j "));
    }

    [Fact]
    public void FixedBindingsCannotBeReplacedAndBlankOverridesRemoveApplicationBindings()
    {
        WorkbenchShortcutField[] fields = [new("undo", "Undo", "Ctrl+Z", "Ctrl+Z", true), Fields[0]];
        Assert.Throws<ArgumentException>(() => WorkbenchShortcutRules.Resolve(fields, new Dictionary<string, string?> { ["undo"] = "Ctrl+J" }));
        var resolved = WorkbenchShortcutRules.Resolve(fields, new Dictionary<string, string?> { ["save"] = null });
        Assert.Null(resolved["save"]);
        Assert.Equal("Ctrl+Z", resolved["undo"]);
    }

    private static void Click(Window window, string label)
    {
        window.GetLogicalDescendants().OfType<Button>().Single(button => Equals(button.Content, label))
              .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
}
