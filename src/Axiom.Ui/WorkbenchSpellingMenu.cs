using Avalonia.Controls;

namespace Axiom.Ui;

public static class WorkbenchSpellingMenu
{
    public static MenuItem Create(string                word
                                , IReadOnlyList<string> suggestions
                                , Action<string>        replace
                                , Action                ignore
                                , Action                addToDictionary
                                , bool                  canAdd)
    {
        var menu = new MenuItem { Header = "Spelling: " + word };
        foreach (var suggestion in suggestions)
        {
            var item = new MenuItem { Header = suggestion };
            item.Click += (_, _) => replace(suggestion);
            menu.Items.Add(item);
        }
        var ignoreItem = new MenuItem { Header = "Ignore" };
        ignoreItem.Click += (_, _) => ignore();
        menu.Items.Add(ignoreItem);
        var addItem = new MenuItem { Header = "Add to dictionary", IsEnabled = canAdd };
        addItem.Click += (_, _) => addToDictionary();
        menu.Items.Add(addItem);
        return menu;
    }
}
