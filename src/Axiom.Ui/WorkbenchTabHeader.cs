using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

namespace Axiom.Ui;

public sealed class WorkbenchTabHeader : StackPanel
{
    public static readonly StyledProperty<string?> TitleProperty = AvaloniaProperty.Register<WorkbenchTabHeader, string?>(nameof(Title));
    public static readonly StyledProperty<string?> IdentityTextProperty = AvaloniaProperty.Register<WorkbenchTabHeader, string?>(nameof(IdentityText));
    public static readonly StyledProperty<string?> DescriptionProperty = AvaloniaProperty.Register<WorkbenchTabHeader, string?>(nameof(Description));
    public static readonly RoutedEvent<RoutedEventArgs> CloseRequestedEvent =
        RoutedEvent.Register<WorkbenchTabHeader, RoutedEventArgs>(nameof(CloseRequested), RoutingStrategies.Bubble);

    private readonly TextBlock _identity = new() { VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _title = new() { VerticalAlignment = VerticalAlignment.Center };

    public Button CloseButton { get; } = new()
    {
        Content                    = "×"
      , MinWidth                   = 28
      , MinHeight                  = 28
      , Padding                    = new Thickness(0)
      , HorizontalContentAlignment = HorizontalAlignment.Center
      , VerticalContentAlignment   = VerticalAlignment.Center
      , Background                 = new SolidColorBrush(Color.Parse("#B91C1C"))
      , Foreground                 = Brushes.White
      , BorderThickness            = new Thickness(0)
    };

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string? IdentityText
    {
        get => GetValue(IdentityTextProperty);
        set => SetValue(IdentityTextProperty, value);
    }

    public string? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public event EventHandler<RoutedEventArgs> CloseRequested
    {
        add => AddHandler(CloseRequestedEvent, value);
        remove => RemoveHandler(CloseRequestedEvent, value);
    }

    public WorkbenchTabHeader()
    {
        Orientation = Orientation.Horizontal;
        Spacing     = 8;
        _identity.IsVisible = false;
        Children.Add(_identity);
        Children.Add(_title);
        Children.Add(CloseButton);
        AutomationProperties.SetName(CloseButton, "Close document tab");
        ToolTip.SetTip(CloseButton, "Close this document; unsaved changes offer Save, Discard, or Cancel");
        CloseButton.Click += (_, eventArgs) =>
        {
            eventArgs.Handled = true;
            RaiseEvent(new RoutedEventArgs(CloseRequestedEvent));
        };
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TitleProperty) _title.Text = Title;
        if (change.Property == IdentityTextProperty)
        {
            _identity.Text      = IdentityText;
            _identity.IsVisible = !string.IsNullOrWhiteSpace(IdentityText);
        }
        if (change.Property == DescriptionProperty)
        {
            ToolTip.SetTip(this, Description);
            AutomationProperties.SetHelpText(this, Description);
            AutomationProperties.SetName(_identity, Description);
        }
    }
}
