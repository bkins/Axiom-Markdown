using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Input;

namespace Axiom.Ui;

public sealed class WorkbenchTitleBar : Grid
{
    public WorkbenchTitleBar()
    {
        ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto");
    }

    public void SetRegions(Control commands, Control title, Control captions)
    {
        Children.Clear();
        Children.Add(commands);
        Children.Add(title);
        Children.Add(captions);
        SetColumn(commands, 0);
        SetColumn(title, 1);
        SetColumn(captions, 2);
        WindowDecorationProperties.SetElementRole(commands, WindowDecorationsElementRole.User);
        WindowDecorationProperties.SetElementRole(title, WindowDecorationsElementRole.TitleBar);
    }
}
