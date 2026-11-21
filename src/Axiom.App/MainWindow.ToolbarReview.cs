using Avalonia.Controls;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal IReadOnlyDictionary<string, bool> VerifyToolbarForReview(string root)
    {
        var checks = new Dictionary<string, bool>();
        var previous = _preferences;
        var tab = Current!;
        var text = tab.Session.Text;
        var dirty = tab.Session.IsDirty;
        var caret = tab.Editor.CaretOffset;
        var undo = tab.Editor.CanUndo;
        try
        {
            checks["SharedTitleBarComposition"] = _commandBar.Child is WorkbenchTitleBar && ReferenceEquals(_captionButtons.Parent, _commandBar.Child);
            _preferences = previous with { ToolbarCommands = "document.save,document.new", ToolbarOnSide = true };
            ApplyPreferences();
            UpdateLayout();
            checks["SideToolbarOrderAndMandatoryMenu"] = _sideCommandHost.IsVisible && _sideCommands.Children.SequenceEqual(new[]
                                                                                                                        {
                                                                                                                            _toolbarControls["document.save"]
                                                                                                                          , _toolbarControls["document.new"]
                                                                                                                        })
                                                        && _topCommands.Children.Count == 2 && ReferenceEquals(_topCommands.Children[0], _mainMenuButton)
                                                        && ReferenceEquals(_topCommands.Children[1], _fileActionToggle);
            var persisted = new EditorPreferencesStore(_paths.Root).Load();
            checks["ToolbarOrderAndPlacementPersist"] = persisted.ToolbarOnSide && persisted.ToolbarCommands == "document.save,document.new";
            CaptureShellForReview(Path.Combine(root, "toolbar-side.png"));
            _preferences = _preferences with { ToolbarCommands = "" };
            ApplyPreferences();
            UpdateLayout();
            checks["AllHiddenToolbarCollapsesSideHost"] = !_sideCommandHost.IsVisible && _sideCommands.Children.Count == 0
                && !_documentCommands.IsVisible && _mainMenuButton.IsVisible;
            CaptureShellForReview(Path.Combine(root, "toolbar-all-hidden.png"));
            _preferences = _preferences with { ToolbarCommands = "document.new,document.save", ToolbarOnSide = false };
            ApplyPreferences();
            checks["ToolbarReturnsToContextRowWithoutDuplicateControls"] = _sideCommands.Children.Count == 0 && _topCommands.Children.Count == 2
                && _documentCommands.Children.Count == 2 && ReferenceEquals(_documentCommands.Children[0], _toolbarControls["document.new"])
                && ReferenceEquals(_documentCommands.Children[1], _toolbarControls["document.save"]);
            checks["ToolbarChangesRetainEditorState"] = ReferenceEquals(Current, tab) && tab.Session.Text == text && tab.Session.IsDirty == dirty
                                                       && tab.Editor.CaretOffset == caret && tab.Editor.CanUndo == undo;
        }
        finally
        {
            _preferences = previous;
            ApplyPreferences();
        }
        return checks;
    }
}
