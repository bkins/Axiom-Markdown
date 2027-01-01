namespace Axiom.App;

internal sealed class UpdateReviewClient : IAutomaticUpdateClient
{
    public bool IsInstalled => true;
    public TaskCompletionSource<string?> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public IProgress<AutomaticUpdateProgress>? Progress { get; private set; }
    public bool Applied { get; private set; }

    public Task<string?> DownloadLatestAsync(CancellationToken cancellationToken, IProgress<AutomaticUpdateProgress>? progress = null)
    {
        Progress = progress;
        return Completion.Task;
    }

    public void ApplyAndRestart() => Applied = true;
}
