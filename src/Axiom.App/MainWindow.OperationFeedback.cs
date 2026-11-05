using Avalonia.Controls;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private readonly WorkbenchOperationMessage _operationMessage = new();
    private readonly WorkbenchOperationProgress _operationProgress = new();
    private readonly WorkbenchOperationProgress _searchOperationProgress = new();
    private readonly Button _operationDetails = new() { Content = "Details…", IsVisible = false };
    private readonly Button _dismissOperationFailure = new() { Content = "Dismiss", IsVisible = false };
    private string? _operationFailure;
    private string _latestOperationInformation = "Ready";
    private bool _restoringOperationFailure;

    private void InitializeOperationFeedback()
    {
        _operationMessage.Compose(_status, _operationDetails, _dismissOperationFailure);
        _searchOperationProgress.CancelButton.Content = "Cancel search";
        _searchOperationProgress.CancelButton.Click += async (_, _) => await CancelContentSearchAsync();
        _status.PropertyChanged += (_, change) =>
        {
            if (change.Property != TextBlock.TextProperty || _restoringOperationFailure) return;
            _latestOperationInformation = _status.Text ?? "";
            if (_operationFailure is not null) RestoreOperationFailure();
        };
        _operationDetails.Click += async (_, _) =>
        {
            if (_operationFailure is not null)
                await ChoiceDialog.ShowAsync(this, "Operation details", _operationFailure, "Close");
        };
        _dismissOperationFailure.Click += (_, _) =>
        {
            _operationFailure = null;
            _operationDetails.IsVisible = false;
            _dismissOperationFailure.IsVisible = false;
            _status.Text = _latestOperationInformation;
            ToolTip.SetTip(_status, _latestOperationInformation);
        };
    }

    private void ShowOperationFailure(string message)
    {
        _operationFailure = message;
        _operationDetails.IsVisible = true;
        _dismissOperationFailure.IsVisible = true;
        RestoreOperationFailure();
    }

    private void RestoreOperationFailure()
    {
        _restoringOperationFailure = true;
        try
        {
            _status.Text = _operationFailure;
        }
        finally
        {
            _restoringOperationFailure = false;
        }
        ToolTip.SetTip(_status, _operationFailure);
    }
}
