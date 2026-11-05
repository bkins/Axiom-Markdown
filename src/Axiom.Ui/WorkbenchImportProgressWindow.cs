using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;

namespace Axiom.Ui;

public sealed class WorkbenchImportProgressWindow<TResult> : Window where TResult : class
{
    private readonly CancellationTokenSource _cancellation;
    private readonly Func<string, CancellationToken, Task<TResult>> _convert;
    private Exception? _error;
    private Task _operation = Task.CompletedTask;

    private WorkbenchImportProgressWindow(string                                       path
                                        , CancellationTokenSource                      cancellation
                                        , Func<string, CancellationToken, Task<TResult>> convert)
    {
        _cancellation = cancellation;
        _convert      = convert;
        Title                 = "Converting to Markdown";
        Width                 = 440;
        SizeToContent         = SizeToContent.Height;
        CanResize             = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var cancel = new Button { Content = "Cancel", IsCancel = true };
        AutomationProperties.SetName(cancel, "Cancel document conversion");
        Content = new StackPanel
                  {
                      Margin   = new Thickness(20)
                    , Spacing  = 14
                    , Children =
                      {
                          new TextBlock { Text = $"Converting {Path.GetFileName(path)}…", TextWrapping = TextWrapping.Wrap }
                        , new ProgressBar { IsIndeterminate = true }
                        , cancel
                      }
                  };
        cancel.Click += (_, _) => Close(null);
        Closed += (_, _) => _cancellation.Cancel();
        Opened += (_, _) => _operation = ConvertAsync(path);
    }

    private async Task ConvertAsync(string path)
    {
        TResult? result = null;
        try
        {
            result = await _convert(path, _cancellation.Token);
        }
        catch (OperationCanceledException) when (_cancellation.IsCancellationRequested)
        {
        }
        catch (Exception error)
        {
            _error = error;
        }
        if (IsVisible) Close(result);
    }

    public static async Task<TResult?> RunAsync(Window                                       owner
                                              , string                                       path
                                              , CancellationToken                            cancellation
                                              , Func<string, CancellationToken, Task<TResult>> convert)
    {
        using var source = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        var window = new WorkbenchImportProgressWindow<TResult>(path, source, convert);
        var result = await window.ShowDialog<TResult?>(owner);
        await window._operation;
        if (window._error is not null) throw new IOException("The document could not be converted. " + window._error.Message, window._error);
        return result;
    }
}
