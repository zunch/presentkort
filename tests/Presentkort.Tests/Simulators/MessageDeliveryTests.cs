using System.Diagnostics;
using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Presentkort.Accounts;
using Presentkort.Simulators.PaymentProvider;
using Presentkort.Tests.TestHost;

namespace Presentkort.Tests.Simulators;

/// <summary>Queued messages reach the webhook through the poller, also after a restart, until the webhook acknowledges them.</summary>
public sealed class MessageDeliveryTests(PostgresContainer postgres)
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(3);

    [Fact]
    public async Task QueuedMessageDeliveredAfterStart()
    {
        var connectionString = await postgres.NewDatabaseAsync();
        Guid account;
        string reference;

        // The webhook cannot be reached, so the message stays queued; then the app stops.
        await using (var app = new PresentkortApp(connectionString))
        {
            app.Webhook.Failure = HttpStatusCode.ServiceUnavailable;
            account = await app.CreateAccountAsync("19900101-1234", "Sara Säljare");
            reference = await app.StartApplicationAsync(account);
            await app.ChooseOutcomeAsync(reference, RecipientAccountApplicationOutcome.Opened);
            await app.RunPollerPassAsync();

            Assert.Equal(("Queued", 0), await MessageAsync(app, reference));
            Assert.Equal(RecipientAccountStatus.Applied, (await app.RecipientAccountAsync(account)).Status);
        }

        // The app starts again: the message is delivered and processed within one interval of the start.
        await using (var app = new PresentkortApp(connectionString,
            new Dictionary<string, string?> { ["Settings:PollerInterval"] = Interval.ToString() }))
        {
            var sinceStart = Stopwatch.StartNew();
            _ = app.Services;
            await WaitUntilAsync(async () => await MessageAsync(app, reference) == ("Delivered", 1), Interval);
            Assert.True(sinceStart.Elapsed <= Interval, $"Delivered {sinceStart.Elapsed} after the start");
            Assert.Equal(RecipientAccountStatus.Opened, (await app.RecipientAccountAsync(account)).Status);

            // A delivery the webhook does not acknowledge leaves the message queued, and a later pass tries again.
            app.Webhook.Failure = HttpStatusCode.InternalServerError;
            await SendAgainAsync(app, reference);
            await Task.Delay(Interval + TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken);
            Assert.Equal(("Queued", 1), await MessageAsync(app, reference));

            app.Webhook.Failure = null;
            await WaitUntilAsync(async () => await MessageAsync(app, reference) == ("Delivered", 2), Interval + TimeSpan.FromSeconds(1));
            Assert.Equal(RecipientAccountStatus.Opened, (await app.RecipientAccountAsync(account)).Status);
        }
    }

    private static async Task<(string Status, int DeliveryCount)> MessageAsync(PresentkortApp app, string reference)
    {
        var status = await app.ScalarAsync<string>("SELECT \"Status\" FROM payment_provider_simulator_message WHERE \"Reference\" = @p", reference);
        var count = await app.ScalarAsync<int>("SELECT \"DeliveryCount\" FROM payment_provider_simulator_message WHERE \"Reference\" = @p", reference);
        return (status, count);
    }

    private static async Task SendAgainAsync(PresentkortApp app, string reference)
    {
        var id = await app.ScalarAsync<Guid>("SELECT \"Id\" FROM payment_provider_simulator_message WHERE \"Reference\" = @p", reference);
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<PaymentProviderSimulator>().SendAgainAsync(id, TestContext.Current.CancellationToken);
    }

    private static async Task WaitUntilAsync(Func<Task<bool>> condition, TimeSpan timeout)
    {
        var waited = Stopwatch.StartNew();
        while (!await condition())
        {
            Assert.True(waited.Elapsed < timeout, $"Not within {timeout}");
            await Task.Delay(50, TestContext.Current.CancellationToken);
        }
    }
}
