using System.Text.Json;
using Axiom.Core;

namespace Axiom.Infrastructure;

public sealed class WorkbenchLayoutStore(string stateRoot)
{
    private string PathName => Path.Combine(stateRoot, "layout.json");

    public MarkdownWorkbenchLayout Load()
    {
        if (!File.Exists(PathName)) return new();
        var layout = JsonSerializer.Deserialize<MarkdownWorkbenchLayout>(File.ReadAllText(PathName));
        if (layout is null || !layout.IsValid) throw new IOException("Workbench pane layout is invalid.");
        return layout;
    }

    public void Save(MarkdownWorkbenchLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        if (!layout.IsValid) throw new ArgumentException("Workbench pane layout is invalid.", nameof(layout));
        Directory.CreateDirectory(stateRoot);
        var temporary = PathName + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(layout));
            File.Move(temporary, PathName, true);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }
}
