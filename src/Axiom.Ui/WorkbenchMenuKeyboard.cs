using Avalonia.Controls;
using Avalonia.Input;

namespace Axiom.Ui;

public sealed class WorkbenchMenuKeyboard
{
    private static readonly IReadOnlyDictionary<Key, string> SectionByKey = new Dictionary<Key, string>
                                                                             {
                                                                                 [Key.F] = "File"
                                                                               , [Key.E] = "Edit"
                                                                               , [Key.M] = "Format"
                                                                               , [Key.T] = "Tools"
                                                                               , [Key.V] = "View"
                                                                               , [Key.H] = "Help"
                                                                             };
    private readonly MenuFlyout _menu;
    private bool _altPressedAlone;

    public WorkbenchMenuKeyboard(MenuFlyout menu)
    {
        ArgumentNullException.ThrowIfNull(menu);
        _menu = menu;
    }

    public WorkbenchMenuKeyboardAction? HandleKeyDown(KeyEventArgs eventArgs)
    {
        ArgumentNullException.ThrowIfNull(eventArgs);
        if (eventArgs.Key is Key.LeftAlt or Key.RightAlt)
        {
            _altPressedAlone = eventArgs.KeyModifiers is KeyModifiers.None or KeyModifiers.Alt;
            return null;
        }

        _altPressedAlone = false;
        if (eventArgs.Key == Key.F10 && eventArgs.KeyModifiers == KeyModifiers.None)
        {
            return new(true, null);
        }

        if (eventArgs.KeyModifiers == KeyModifiers.Alt && TryGetAvailableSection(eventArgs.Key, out var section))
        {
            return new(false, section);
        }

        return null;
    }

    public WorkbenchMenuKeyboardAction? HandleKeyUp(KeyEventArgs eventArgs)
    {
        ArgumentNullException.ThrowIfNull(eventArgs);
        if (eventArgs.Key is not (Key.LeftAlt or Key.RightAlt))
        {
            return null;
        }

        var focusMenu = _altPressedAlone;
        _altPressedAlone = false;
        return focusMenu ? new(true, null) : null;
    }

    private bool TryGetAvailableSection(Key key, out string? section)
    {
        section = null;
        if (!SectionByKey.TryGetValue(key, out var expectedSection))
        {
            return false;
        }

        var isAvailable = _menu.Items.OfType<MenuItem>()
                           .Any(item => string.Equals(item.Header?.ToString()?.Replace("_", "")
                                                    , expectedSection
                                                    , StringComparison.OrdinalIgnoreCase));
        if (isAvailable)
        {
            section = expectedSection;
        }

        return isAvailable;
    }
}
