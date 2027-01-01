using Axiom.App;

namespace Axiom.Markdown.Tests;

internal sealed class DelayedUpdateClient : IAutomaticUpdateClient
{
    public bool IsInstalled => true;
    public TaskCompletionSource<string?> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public bool Applied { get; private set; }

    public Task<string?> DownloadLatestAsync(CancellationToken cancellationToken, IProgress<AutomaticUpdateProgress>? progress = null)
    {
        return Completion.Task;
    }

    public void ApplyAndRestart() => Applied = true;
}
