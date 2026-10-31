using Avalonia.Media;

namespace Axiom.Ui;

public sealed record WorkbenchPalette(bool   IsDark
                                    , IBrush Page
                                    , IBrush Surface
                                    , IBrush Border
                                    , IBrush Text
                                    , IBrush WarningPage
                                    , IBrush WarningText
                                    , IBrush WarningBorder);
