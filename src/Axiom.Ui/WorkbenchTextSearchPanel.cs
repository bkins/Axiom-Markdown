using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

namespace Axiom.Ui;

public sealed class WorkbenchTextSearchPanel : UserControl
{
    public TextBox Query { get; } = new() { PlaceholderText = "Find text in saved Markdown" };
    public ListBox Results { get; } = new();
    public TextBlock Status { get; } = new() { Text = "Open a folder and enter text to search saved Markdown.", TextWrapping = TextWrapping.Wrap };
    public Button SearchButton { get; } = new() { Content = "Search" };
    public Button CancelButton { get; } = new() { Content = "Cancel", IsVisible = false };
    public Button OpenButton { get; } = new() { Content = "Open match", IsEnabled = false };
    public Button CloseButton { get; } = new() { Content = "Close", IsVisible = false };

    public WorkbenchTextSearchPanel()
    {
        var grid = new Grid
                   {
                       RowDefinitions = new RowDefinitions("Auto,Auto,Auto,*")
                     , RowSpacing     = 6
                   };
        var actions = new WrapPanel
                      {
                          Orientation = Orientation.Horizontal
                        , Children    = { SearchButton, CancelButton, OpenButton, CloseButton }
                      };
        foreach (var button in actions.Children) button.Margin = new Thickness(0, 0, 4, 4);
        grid.Children.Add(Query);
        grid.Children.Add(actions);
        grid.Children.Add(Status);
        grid.Children.Add(Results);
        Grid.SetRow(actions, 1);
        Grid.SetRow(Status, 2);
        Grid.SetRow(Results, 3);
        Content = grid;
        Query.KeyDown += (_, eventArgs) =>
        {
            if (eventArgs.Key != Key.Enter) return;
            eventArgs.Handled = true;
            if (SearchButton.IsEnabled) SearchButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        };
        Results.KeyDown += (_, eventArgs) =>
        {
            if (eventArgs.Key != Key.Enter) return;
            eventArgs.Handled = true;
            OpenSelected();
        };
        Results.DoubleTapped += (_, _) => OpenSelected();
        Avalonia.Automation.AutomationProperties.SetName(Query, "Search saved Markdown contents");
        Avalonia.Automation.AutomationProperties.SetName(Results, "Workspace search results");
        Avalonia.Automation.AutomationProperties.SetName(Status, "Workspace search status");
    }

    public void ConfigureResults<TResult>(Func<TResult, WorkbenchTextSearchRow> describe) where TResult : class
    {
        ArgumentNullException.ThrowIfNull(describe);
        Results.ItemTemplate = new FuncDataTemplate<TResult>((result, _) =>
        {
            if (result is null) return new TextBlock();
            var row = describe(result);
            return new StackPanel
            {
                Margin   = new Thickness(0, 3)
              , Children =
                {
                    new TextBlock { Text = row.RelativePath, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis }
                  , new TextBlock { Text = row.Excerpt, TextTrimming = TextTrimming.CharacterEllipsis }
                  , new TextBlock { Text = "Line " + row.LineNumber, Opacity = 0.7 }
                }
            };
        });
    }

    private void OpenSelected()
    {
        if (Results.SelectedItem is not null && OpenButton.IsEnabled) OpenButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
}
