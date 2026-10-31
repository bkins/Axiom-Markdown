using Axiom.Ui;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private static readonly IReadOnlyDictionary<string, string?> StandardShortcuts = new Dictionary<string, string?>
    {
        ["application.palette"]    = "Ctrl+Shift+P"
      , ["document.new"]           = "Ctrl+N"
      , ["document.open"]          = "Ctrl+O"
      , ["document.save"]          = "Ctrl+S"
      , ["document.saveAll"]       = "Ctrl+Shift+S"
      , ["document.close"]         = "Ctrl+W"
      , ["editor.find"]            = "Ctrl+F"
      , ["editor.format.bold"]     = "Ctrl+B"
      , ["editor.format.italic"]   = "Ctrl+I"
      , ["view.reading"]           = "Ctrl+Shift+R"
    };
}
