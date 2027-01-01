using Avalonia;
using Avalonia.Controls;
using Axiom.Infrastructure;

namespace Axiom.App;

[System.Runtime.Versioning.SupportedOSPlatform("windows")]
internal sealed class ExplorerWorkspaceMenuWindow : Window
{
    internal ExplorerWorkspaceMenuWindow(string edition)
    {
        Title = "Explorer workspace menu";
        Width = 460;
        SizeToContent = SizeToContent.Height;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var status = new TextBlock { TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        var enable = new Button { Content = $"Use Axiom {edition}" };
        var remove = new Button { Content = "Remove Explorer command" };
        var close = new Button { Content = "Close" };

        var menu = new ExplorerWorkspaceMenu();

        void Refresh()
        {
            var selected = menu.ReadEdition();
            status.Text = selected is null
                ? "Open As Axiom Workspace is off."
                : $"Open As Axiom Workspace uses Axiom {selected}.";
            remove.IsEnabled = selected is not null;
        }

        void Run(Action action)
        {
            try
            {
                action();
                Refresh();
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                status.Text = failure.Message;
            }
        }

        if (OperatingSystem.IsWindows())
        {
            Run(Refresh);
            enable.Click += (_, _) => Run(() => menu.SetEdition(edition, Environment.ProcessPath ?? "", new AppDataPaths().Root));
            remove.Click += (_, _) => Run(menu.Remove);
        }
        else
        {
            status.Text = "This option is available on Windows.";
            enable.IsEnabled = remove.IsEnabled = false;
        }

        close.Click += (_, _) => Close();
        Content = new StackPanel
                  {
                      Margin = new Thickness(16)
                    , Spacing = 10
                    , Children = { status, enable, remove, close }
                  };
    }
}