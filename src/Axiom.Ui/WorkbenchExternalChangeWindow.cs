using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Axiom.Ui;

public sealed class WorkbenchExternalChangeWindow : Window
{
    public WorkbenchExternalChangeWindow(string title
                                       , string localText
                                       , string externalText)
    {
        Title                 = title;
        Width                 = 1040;
        Height                = 680;
        MinWidth              = 720;
        MinHeight             = 420;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var localVersion = CreateVersionText(localText, "Your version");
        var diskVersion  = CreateVersionText(externalText, "Saved version");
        var buttons      = CreateChoices();
        var content      = new Grid
                           {
                               Margin         = new Thickness(12)
                             , RowDefinitions = new RowDefinitions("Auto,*,Auto")
                             , ColumnDefinitions = new ColumnDefinitions("*,*")
                             , RowSpacing     = 10
                             , ColumnSpacing  = 10
                           };
        var explanation = new TextBlock
                          {
                              Text         = "This file changed on disk while your buffer also has edits. Compare both versions, then choose how to continue."
                            , TextWrapping = TextWrapping.Wrap
                          };
        Grid.SetColumnSpan(explanation, 2);
        content.Children.Add(explanation);
        content.Children.Add(localVersion);
        Grid.SetColumn(diskVersion, 1);
        content.Children.Add(diskVersion);
        Grid.SetRow(localVersion, 1);
        Grid.SetRow(diskVersion, 1);
        Grid.SetRow(buttons, 2);
        Grid.SetColumnSpan(buttons, 2);
        content.Children.Add(buttons);
        Content = content;
    }

    private static TextBox CreateVersionText(string text, string name)
    {
        var editor = new TextBox
                     {
                         Text         = text
                       , IsReadOnly   = true
                       , AcceptsReturn = true
                       , TextWrapping = TextWrapping.NoWrap
                     };
        ScrollViewer.SetVerticalScrollBarVisibility(editor, Avalonia.Controls.Primitives.ScrollBarVisibility.Auto);
        ScrollViewer.SetHorizontalScrollBarVisibility(editor, Avalonia.Controls.Primitives.ScrollBarVisibility.Auto);
        AutomationProperties.SetName(editor, name);
        return editor;
    }

    private StackPanel CreateChoices()
    {
        var buttons = new StackPanel
                      {
                          Orientation         = Orientation.Horizontal
                        , Spacing             = 8
                        , HorizontalAlignment = HorizontalAlignment.Right
                      };
        AddChoice(buttons, "Use my edits", WorkbenchExternalChangeChoice.UseLocal);
        AddChoice(buttons, "Reload disk version", WorkbenchExternalChangeChoice.ReloadFromDisk);
        AddChoice(buttons, "Keep editing", WorkbenchExternalChangeChoice.KeepEditing, isDefault: true, isCancel: true);
        return buttons;
    }

    private void AddChoice(StackPanel buttons
                         , string label
                         , WorkbenchExternalChangeChoice choice
                         , bool isDefault = false
                         , bool isCancel = false)
    {
        var button = new Button
                     {
                         Content   = label
                       , MinWidth  = 120
                       , IsDefault = isDefault
                       , IsCancel  = isCancel
                     };
        AutomationProperties.SetName(button, label);
        button.Click += (_, _) => Close(choice);
        buttons.Children.Add(button);
    }
}
