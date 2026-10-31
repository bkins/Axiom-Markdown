using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Styling;
using Xunit;

namespace Axiom.Ui.Tests;

public sealed class WorkbenchAppearanceTests
{
    [AvaloniaFact]
    public void ExplicitChoicesOverrideSystemAndUnknownChoicesUseSystem()
    {
        Assert.True(WorkbenchAppearance.Resolve("Dark", ThemeVariant.Light).IsDark);
        Assert.False(WorkbenchAppearance.Resolve("Light", ThemeVariant.Dark).IsDark);
        Assert.True(WorkbenchAppearance.Resolve("System", ThemeVariant.Dark).IsDark);
        Assert.False(WorkbenchAppearance.Resolve("System", ThemeVariant.Light).IsDark);
        Assert.True(WorkbenchAppearance.Resolve("unsupported", ThemeVariant.Dark).IsDark);
        Assert.Equal(ThemeVariant.Default, WorkbenchAppearance.RequestedVariant("unsupported"));
    }

    [AvaloniaFact]
    public void PalettesRetainOriginalColorsAndCannotBeMutatedByAnotherHostRegion()
    {
        var dark = WorkbenchAppearance.Resolve("Dark", ThemeVariant.Light);
        var light = WorkbenchAppearance.Resolve("Light", ThemeVariant.Dark);
        Assert.Equal(Color.Parse("#111827"), Assert.IsType<ImmutableSolidColorBrush>(dark.Page).Color);
        Assert.Equal(Color.Parse("#FFFFFF"), Assert.IsType<ImmutableSolidColorBrush>(light.Page).Color);
        Assert.Equal(Color.Parse("#FDE68A"), Assert.IsType<ImmutableSolidColorBrush>(dark.WarningText).Color);
        Assert.Equal(Color.Parse("#78350F"), Assert.IsType<ImmutableSolidColorBrush>(light.WarningText).Color);
        Assert.Same(dark, WorkbenchAppearance.Resolve("System", ThemeVariant.Dark));
    }
}
