using Avalonia.Controls;

namespace Axiom.Ui;

public static class WorkbenchWindowChrome
{
    public static void Apply(Window window, Control captions, bool compact)
    {
        window.ExtendClientAreaToDecorationsHint  = compact && OperatingSystem.IsWindows();
        window.ExtendClientAreaTitleBarHeightHint = 36;
        window.WindowDecorations                = window.ExtendClientAreaToDecorationsHint ? WindowDecorations.BorderOnly : WindowDecorations.Full;
        captions.IsVisible                      = window.ExtendClientAreaToDecorationsHint;
    }
}
