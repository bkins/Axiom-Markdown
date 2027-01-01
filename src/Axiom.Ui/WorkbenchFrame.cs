using Avalonia.Controls;

namespace Axiom.Ui;

public sealed class WorkbenchFrame : Grid
{
    public WorkbenchFrame()
    {
        ColumnDefinitions = new ColumnDefinitions("280,5,*,5,0,44");
        RowDefinitions    = new RowDefinitions("*,0,0");
    }
}
