using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Axiom.Ui;

public sealed class WorkbenchDocumentDetailsWindow : Window
{
    public WorkbenchDocumentDetailsWindow(string title
                                         , string details)
    {
        Title                  = title;
        Width                  = 680;
        Height                 = 440;
        MinWidth               = 480;
        MinHeight              = 320;
        WindowStartupLocation  = WindowStartupLocation.CenterOwner;

        var detailsText = new TextBox
                          {
                              Text                       = details
                            , IsReadOnly                 = true
                            , AcceptsReturn              = true
                            , TextWrapping               = Avalonia.Media.TextWrapping.Wrap
                          };
        ScrollViewer.SetVerticalScrollBarVisibility(detailsText, Avalonia.Controls.Primitives.ScrollBarVisibility.Auto);
        ScrollViewer.SetHorizontalScrollBarVisibility(detailsText, Avalonia.Controls.Primitives.ScrollBarVisibility.Auto);
        AutomationProperties.SetName(detailsText, "Document details");

        var closeButton = new Button
                          {
                              Content             = "Close"
                            , HorizontalAlignment = HorizontalAlignment.Right
                            , MinWidth             = 92
                            , IsDefault            = true
                            , IsCancel             = true
                          };
        AutomationProperties.SetName(closeButton, "Close document details");
        closeButton.Click += (_, _) => Close();

        var content = new Grid
                      {
                          Margin            = new Thickness(12)
                        , RowDefinitions    = new RowDefinitions("*,Auto")
                        , RowSpacing        = 10
                      };
        content.Children.Add(detailsText);
        Grid.SetRow(closeButton, 1);
        content.Children.Add(closeButton);
        Content = content;
    }
}
