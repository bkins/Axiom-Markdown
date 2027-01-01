using Axiom.App;
using Axiom.Core;
using Xunit;

namespace Axiom.Markdown.Tests;

public sealed class UpdateCancellationTests
{
    [Fact]
    public async Task CancellationPreventsAnUncooperativeClientFromPublishingAnUpdate()
    {
        FeatureAccess.Initialize(_ => new(true, "isolated test"));
        try
        {
            var client = new DelayedUpdateClient();
            var service = new AutomaticUpdateService(_ => client);
            using var cancellation = new CancellationTokenSource();
            var check = service.CheckAsync(new(), cancellation.Token);
            cancellation.Cancel();
            client.Completion.SetResult("0.2.0");
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => check);
            Assert.Null(service.ReadyVersion);
            Assert.False(client.Applied);
        }
        finally
        {
            FeatureAccess.Initialize(_ => new(false, "test ended"));
        }
    }

    [Fact]
    public async Task ChangingChannelRejectsAnAlreadyDownloadedUpdate()
    {
        FeatureAccess.Initialize(_ => new(true, "isolated test"));
        try
        {
            var client = new DelayedUpdateClient();
            var service = new AutomaticUpdateService(_ => client);
            var check = service.CheckAsync(new(Channel: "stable"), CancellationToken.None);
            client.Completion.SetResult("0.2.0");
            await check;
            Assert.Throws<InvalidOperationException>(() => service.ApplyAndRestart(new(Channel: "preview")));
            Assert.False(client.Applied);
        }
        finally
        {
            FeatureAccess.Initialize(_ => new(false, "test ended"));
        }
    }
}
