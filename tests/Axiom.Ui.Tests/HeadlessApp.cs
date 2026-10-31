using Avalonia;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Themes.Fluent;

[assembly: AvaloniaTestApplication(typeof(Axiom.Ui.Tests.HeadlessApp))]

namespace Axiom.Ui.Tests;

public sealed class HeadlessApp : Application
{
    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
    }

    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<HeadlessApp>()
                         .UseHeadless(new AvaloniaHeadlessPlatformOptions());
    }
}
