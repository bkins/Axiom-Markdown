using AvaloniaEdit;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private Task EditCurrentAsync(Action<TextEditor> action)
    {
        if (Current is { } tab)
        {
            action(tab.Editor);
            tab.Editor.Focus();
        }
        return Task.CompletedTask;
    }
}
