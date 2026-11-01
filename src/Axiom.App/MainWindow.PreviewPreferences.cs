using Axiom.Core;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private ExportSnapshot CaptureExportSnapshot(EditorTab tab)
    {
        return new(tab.Session.Text, tab.Session.Path, _preferences.PreserveLineBreaks);
    }
}
