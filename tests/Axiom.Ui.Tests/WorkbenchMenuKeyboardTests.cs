using Avalonia.Controls;
using Avalonia.Input;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchMenuKeyboardTests
{
    [Theory]
    [InlineData(Key.LeftAlt)]
    [InlineData(Key.RightAlt)]
    public void AltAloneFocusesMenuAfterRelease(Key altKey)
    {
        var keyboard = new WorkbenchMenuKeyboard(CreateMenu("File", "Edit"));

        Assert.Null(keyboard.HandleKeyDown(new KeyEventArgs { Key = altKey }));
        var action = keyboard.HandleKeyUp(new KeyEventArgs { Key = altKey });

        Assert.NotNull(action);
        Assert.True(action.FocusMenu);
        Assert.Null(action.Section);
    }

    [Theory]
    [InlineData(Key.F, "File")]
    [InlineData(Key.E, "Edit")]
    [InlineData(Key.M, "Format")]
    [InlineData(Key.T, "Tools")]
    [InlineData(Key.V, "View")]
    [InlineData(Key.H, "Help")]
    public void AltAcceleratorOpensOnlyRegisteredSection(Key key
                                                       , string section)
    {
        var keyboard = new WorkbenchMenuKeyboard(CreateMenu(section));

        var action = keyboard.HandleKeyDown(new KeyEventArgs { Key = key, KeyModifiers = KeyModifiers.Alt });

        Assert.NotNull(action);
        Assert.False(action.FocusMenu);
        Assert.Equal(section, action.Section);
    }

    [Fact]
    public void F10FocusesMenuWithoutOpeningASection()
    {
        var keyboard = new WorkbenchMenuKeyboard(CreateMenu("File"));

        var action = keyboard.HandleKeyDown(new KeyEventArgs { Key = Key.F10 });

        Assert.NotNull(action);
        Assert.True(action.FocusMenu);
        Assert.Null(action.Section);
    }

    [Fact]
    public void MissingSectionAndShiftF10RemainAvailableToOtherKeyboardRoutes()
    {
        var keyboard = new WorkbenchMenuKeyboard(CreateMenu("File"));

        Assert.Null(keyboard.HandleKeyDown(new KeyEventArgs { Key = Key.H, KeyModifiers = KeyModifiers.Alt }));
        Assert.Null(keyboard.HandleKeyDown(new KeyEventArgs { Key = Key.F10, KeyModifiers = KeyModifiers.Shift }));
    }

    [Fact]
    public void AcceleratorsFollowTheCurrentlyComposedSections()
    {
        var menu = CreateMenu("File");
        var keyboard = new WorkbenchMenuKeyboard(menu);

        Assert.Null(keyboard.HandleKeyDown(new KeyEventArgs { Key = Key.H, KeyModifiers = KeyModifiers.Alt }));
        menu.Items.Add(new MenuItem { Header = "Help" });
        Assert.Equal("Help", keyboard.HandleKeyDown(new KeyEventArgs { Key = Key.H, KeyModifiers = KeyModifiers.Alt })?.Section);
        menu.Items.RemoveAt(1);
        Assert.Null(keyboard.HandleKeyDown(new KeyEventArgs { Key = Key.H, KeyModifiers = KeyModifiers.Alt }));
    }

    [Fact]
    public void AltAcceleratorDoesNotAlsoFocusMenuOnRelease()
    {
        var keyboard = new WorkbenchMenuKeyboard(CreateMenu("File"));
        keyboard.HandleKeyDown(new KeyEventArgs { Key = Key.LeftAlt, KeyModifiers = KeyModifiers.Alt });
        var accelerator = keyboard.HandleKeyDown(new KeyEventArgs { Key = Key.F, KeyModifiers = KeyModifiers.Alt });

        Assert.Equal("File", accelerator?.Section);
        Assert.Null(keyboard.HandleKeyUp(new KeyEventArgs { Key = Key.LeftAlt }));
    }

    private static MenuFlyout CreateMenu(params string[] sectionNames)
    {
        var menu = new MenuFlyout();
        foreach (var sectionName in sectionNames)
        {
            menu.Items.Add(new MenuItem { Header = sectionName });
        }

        return menu;
    }
}
