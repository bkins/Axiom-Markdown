using Avalonia.Controls;
using Avalonia.Threading;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private readonly Border _helpHost = new() { IsVisible = false };
    private MarkdownHelpPanel? _helpPanel;
    private double _helpWidth = 340;

    private Task ShowHelpAsync(string? context = null, Window? owner = null)
    {
        if (owner is not null)
        {
            var dialog = new Window
                         {
                             Title                 = "Axiom Markdown Help"
                           , Width                 = 900
                           , Height                = 700
                           , MinWidth              = 440
                           , MinHeight             = 350
                           , WindowStartupLocation = WindowStartupLocation.CenterOwner
                         };
            var content = new MarkdownHelpPanel(_paths.Root, _appearance, dialog.Close);
            content.SelectContext(context);
            dialog.Content = content;
            dialog.Show(owner);
            Dispatcher.UIThread.Post(() => content.Browser.Search.Focus(), DispatcherPriority.Loaded);
            return Task.CompletedTask;
        }
        _helpPanel ??= new MarkdownHelpPanel(_paths.Root, _appearance, () =>
        {
            _helpHost.IsVisible = false;
            ApplyShellLayout();
            Current?.Editor.TextArea.Focus();
        }, delta =>
        {
            _helpWidth = Math.Clamp(_helpWidth + delta, 280, Math.Max(280, Bounds.Width - 550));
            ApplyShellLayout();
        });
        _helpHost.Child = _helpPanel;
        _helpHost.IsVisible = true;
        _helpPanel.SetAppearance(_appearance);
        _helpPanel.SelectContext(context);
        ApplyShellLayout();
        Dispatcher.UIThread.Post(() => _helpPanel.Browser.Search.Focus(), DispatcherPriority.Loaded);
        return Task.CompletedTask;
    }

    private string HelpContext()
    {
        return _folderFiles.IsKeyboardFocusWithin || _folderFilter.IsKeyboardFocusWithin ? "Filename filter" : "Documents";
    }
}
