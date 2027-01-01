using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchShellTests
{
    [AvaloniaFact]
    public void HostRegionsComposeInOrderWithoutRecreatingDocumentsOrSuppressingNotices()
    {
        var commands = new Border();
        var notice = new Border { IsVisible = true };
        var footer = new Border();
        var side = new Border();
        var body = new WorkbenchFrame();
        var document = new TextBox { Text = "unsaved text" };
        body.Children.Add(document);
        var shell = new WorkbenchShell();
        shell.Compose([commands, notice], footer, side, body);
        shell.Compose([commands, notice], footer, side, body);
        Assert.Equal(new Control[] { commands, notice, footer, side, body }, shell.Children);
        Assert.Equal(Dock.Top, DockPanel.GetDock(notice));
        Assert.Equal(Dock.Bottom, DockPanel.GetDock(footer));
        Assert.Equal(Dock.Left, DockPanel.GetDock(side));
        Assert.True(notice.IsVisible);
        Assert.Same(document, Assert.Single(body.Children));
        Assert.Equal("unsaved text", document.Text);
        Assert.Equal(6, body.ColumnDefinitions.Count);
        Assert.Equal(3, body.RowDefinitions.Count);
    }
}
