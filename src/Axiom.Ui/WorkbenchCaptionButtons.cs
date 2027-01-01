using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Input;
using Avalonia.Layout;

namespace Axiom.Ui;

public sealed class WorkbenchCaptionButtons : StackPanel
{
    private Window? _owner;

    public WorkbenchCaptionButtons()
    {
        Orientation = Orientation.Horizontal;
    }

    public void Attach(Window owner, string productName)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentException.ThrowIfNullOrWhiteSpace(productName);
        if (_owner is not null)
        {
            if (!ReferenceEquals(_owner, owner))
            {
                throw new InvalidOperationException("Caption controls already belong to another window.");
            }
            return;
        }

        _owner = owner;
        AddButton("Minimize " + productName
                 , "minimize"
                 , WindowDecorationsElementRole.MinimizeButton
                 , () => owner.WindowState = WindowState.Minimized);
        AddButton("Maximize or restore " + productName
                 , "maximize"
                 , WindowDecorationsElementRole.MaximizeButton
                 , () => owner.WindowState = owner.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized);
        AddButton("Close " + productName
                 , "close"
                 , WindowDecorationsElementRole.CloseButton
                 , owner.Close);
    }

    private void AddButton(string                       name
                         , string                       icon
                         , WindowDecorationsElementRole role
                         , Action                       action)
    {
        var button = new Button
                     {
                         Content = new WorkbenchIcon(WorkbenchIcons.GeometryFor(icon))
                                   {
                                       Width  = 12
                                     , Height = 12
                                   }
                     };
        button.Classes.Add("caption");
        button.Classes.Set("close", role == WindowDecorationsElementRole.CloseButton);
        AutomationProperties.SetName(button, name);
        WindowDecorationProperties.SetElementRole(button, role);
        button.Click += (_, _) => action();
        Children.Add(button);
    }
}
