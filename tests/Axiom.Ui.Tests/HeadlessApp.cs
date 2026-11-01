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
        Styles.Add(new Avalonia.Markup.Xaml.Styling.StyleInclude(new Uri("avares://Axiom.Ui/"))
                   {
                       Source = new Uri("avares://AvaloniaEdit/Themes/Fluent/AvaloniaEdit.xaml")
                   });
        Styles.Add(new Avalonia.Markup.Xaml.Styling.StyleInclude(new Uri("avares://Axiom.Ui/"))
                   {
                       Source = new Uri("avares://Axiom.Ui/WorkbenchStyles.axaml")
                   });
    }

    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<HeadlessApp>()
                         .UseHeadless(new AvaloniaHeadlessPlatformOptions());
    }
}
