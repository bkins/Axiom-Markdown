using Avalonia.Controls;
using Avalonia.Interactivity;
using Axiom.Core;

namespace Axiom.App;

public sealed partial class MainWindow
{
    internal async Task<IReadOnlyDictionary<string, bool>> VerifyUpdateSettingsForReviewAsync()
    {
        var checks = new Dictionary<string, bool>();
        var previous = Enum.GetValues<OptionalFeature>().ToDictionary(feature => feature, FeatureAccess.Evaluate);
        var previousUpdates = _updates;
        FeatureAccess.Initialize(_ => new(true, "isolated review"));
        try
        {
            var original = UpdatePreferencesStore.Load();
            var operation = ConfigureUpdatesAsync();
            var settings = await WaitForLinkDialogForReviewAsync<WorkbenchUpdateSettingsWindow>();
            settings.ChannelField.SelectedIndex = 1;
            settings.AutomaticField.IsChecked = false;
            settings.CancelButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await operation;
            checks["CancelUpdateSettingsRetainsPreferences"] = UpdatePreferencesStore.Load() == original;
            operation = ConfigureUpdatesAsync();
            settings = await WaitForLinkDialogForReviewAsync<WorkbenchUpdateSettingsWindow>();
            settings.ChannelField.SelectedIndex = 1;
            settings.AutomaticField.IsChecked = false;
            settings.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await operation;
            var updated = UpdatePreferencesStore.Load();
            checks["UpdateSettingsPersistEditionChannelAndAutomaticChoice"] = updated.Channel == "preview" && !updated.Enabled;
            checks["UpdateSettingsUseMarkdownFeed"] = VelopackUpdateClient.Repository.EndsWith("/Axiom-Markdown", StringComparison.Ordinal);
            var client = new UpdateReviewClient();
            _updates = new AutomaticUpdateService(_ => client);
            var check = CheckUpdatesAsync(true);
            var progress = await WaitForLinkDialogForReviewAsync<WorkbenchUpdateProgressWindow>();
            checks["UpdateProgressAppearsBeforeTheClientCompletes"] = progress.IsVisible && progress.Progress.IsIndeterminate
                && progress.Message.Text == "Checking for updates…" && !client.Completion.Task.IsCompleted;
            client.Progress!.Report(new("Downloading review fixture… 42%", 42));
            await Task.Delay(100);
            checks["UpdateProgressDisplaysTheClientPercentage"] = !progress.Progress.IsIndeterminate && progress.Progress.Value == 42;
            progress.CancelButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            client.Completion.SetResult("0.2.0");
            try
            {
                await check;
            }
            catch (OperationCanceledException)
            {
            }
            checks["CancelUpdatePreventsLateFixturePublication"] = progress.WasClosed && _updates.ReadyVersion is null && !client.Applied;
        }
        finally
        {
            _updates = previousUpdates;
            FeatureAccess.Initialize(feature => previous[feature]);
        }
        return checks;
    }
}
