using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Styling;

namespace Axiom.Ui;

public static class WorkbenchAppearance
{
    private static readonly WorkbenchPalette Light = CreatePalette(false);
    private static readonly WorkbenchPalette Dark  = CreatePalette(true);

    public static ThemeVariant RequestedVariant(string preference)
    {
        return preference switch
        {
            "Light" => ThemeVariant.Light
          , "Dark"  => ThemeVariant.Dark
          , _       => ThemeVariant.Default
        };
    }

    public static WorkbenchPalette Resolve(string preference, ThemeVariant actualVariant)
    {
        var requested = RequestedVariant(preference);
        return requested == ThemeVariant.Dark || requested == ThemeVariant.Default && actualVariant == ThemeVariant.Dark
            ? Dark
            : Light;
    }

    private static WorkbenchPalette CreatePalette(bool dark)
    {
        return new WorkbenchPalette(dark
                                  , Brush(dark ? "#111827" : "#FFFFFF")
                                  , Brush(dark ? "#1F2937" : "#F3F4F6")
                                  , Brush(dark ? "#374151" : "#CBD5E1")
                                  , Brush(dark ? "#E5E7EB" : "#1F2937")
                                  , Brush(dark ? "#451A03" : "#FEF3C7")
                                  , Brush(dark ? "#FDE68A" : "#78350F")
                                  , Brush(dark ? "#D97706" : "#F59E0B"));
    }

    private static ImmutableSolidColorBrush Brush(string value) => new(Color.Parse(value));
}
