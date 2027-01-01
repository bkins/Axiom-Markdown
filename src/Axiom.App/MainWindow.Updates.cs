using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.Threading;
using AvaloniaEdit;
using AvaloniaEdit.Highlighting;
using Axiom.Core;
using Axiom.Infrastructure;

namespace Axiom.App;

public sealed partial class MainWindow
{
    private AutomaticUpdatePreferencesStore UpdatePreferencesStore => new(_paths);

    private async Task ConfigureUpdatesAsync()
    {
        FeatureAccess.Require(OptionalFeature.Updates);
        var current = UpdatePreferencesStore.Load();
        var window = new WorkbenchUpdateSettingsWindow(new(current.Channel, current.Enabled));
        var choice = await window.ShowDialog<WorkbenchUpdateSettings?>(this);
        if (choice is null) return;
        UpdatePreferencesStore.Save(new(choice.AutomaticChecks, choice.Channel));
        _status.Text = "Update settings saved. Check for updates when ready.";
    }

    private async Task CheckUpdatesAsync(bool showResult)
    {
        if (!FeatureAccess.Evaluate(OptionalFeature.Updates).Allowed)
        {
            if (showResult)
            {
                FeatureAccess.Require(OptionalFeature.Updates);
            }

            return;
        }

        AutomaticUpdatePreferences preferences;
        try
        {
            preferences = UpdatePreferencesStore.Load();
        }
        catch (Exception error) when (!showResult && error is IOException or UnauthorizedAccessException or ArgumentException or System.Text.Json.JsonException)
        {
            _status.Text = "Update settings unavailable: " + error.Message;
            return;
        }
        if (!showResult && !preferences.Enabled) return;
        _updateCancellation?.Cancel();
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
        _updateCancellation = cancellation;
        WorkbenchUpdateProgressWindow? window = null;
        try
        {
            if (showResult)
            {
                window = new WorkbenchUpdateProgressWindow(cancellation.Cancel, "Axiom Markdown updates", "Checking for updates…");
                window.Show(this);
            }
            var message = await _updates.CheckAsync(preferences
                                                  , cancellation.Token
                                                  , new Progress<AutomaticUpdateProgress>(progress =>
            {
                if (!ReferenceEquals(_updateCancellation, cancellation) || cancellation.IsCancellationRequested || _closing) return;
                _status.Text = progress.Message;
                if (window is { WasClosed: false }) window.SetProgress(progress.Message, progress.Percentage);
            }));
            if (window is { WasClosed: false }) window.Close();
            _status.Text = message;
            if (showResult)
            {
                await ChoiceDialog.ShowAsync(this
                                           , "Updates"
                                           , message
                                           , "OK");
            }
        }
        catch (Exception error)when (!showResult)
        {
            _status.Text = "Update check: " + error.Message;
        }
        finally
        {
            if (window is { WasClosed: false }) window.Close();
            if (ReferenceEquals(_updateCancellation, cancellation)) _updateCancellation = null;
        }
    }

    private async Task ApplyUpdateAsync()
    {
        FeatureAccess.Require(OptionalFeature.Updates);
        if (_updates.ReadyVersion is null)
        {
            throw new IOException("No update is downloaded. Check for updates first.");
        }

        if (Documents.Any(tab => tab.Session.IsDirty))
        {
            throw new IOException("Save or close unsaved documents before restarting to update.");
        }

        if (await ChoiceDialog.ShowAsync(this
                                       , "Restart to update?"
                                       , "Install downloaded version " + _updates.ReadyVersion + " and restart?"
                                       , "Restart"
                                       , "Cancel") == "Restart")
        {
            _updates.ApplyAndRestart(UpdatePreferencesStore.Load());
        }
    }
}
