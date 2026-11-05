using Avalonia.Controls;
using Avalonia.Media;

namespace Axiom.Ui;

public sealed class WorkbenchOperationMessage : Grid
{
    public WorkbenchOperationMessage()
    {
        ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto");
    }

    public void Compose(TextBlock message, Button details, Button dismiss)
    {
        Children.Clear();
        message.TextTrimming = TextTrimming.CharacterEllipsis;
        SetColumn(message, 0);
        SetColumn(details, 1);
        SetColumn(dismiss, 2);
        Children.Add(message);
        Children.Add(details);
        Children.Add(dismiss);
    }
}
