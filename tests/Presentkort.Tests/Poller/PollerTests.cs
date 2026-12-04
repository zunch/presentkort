using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Presentkort.Shared.Configuration;
using Presentkort.Shared.Polling;
using Presentkort.Simulators.PaymentProvider;
using Presentkort.Tests.TestHost;

namespace Presentkort.Tests.Poller;

/// <summary>The poller runs every registered handler at start and every interval, isolating each handler's failure (ADR-004).</summary>
public sealed class PollerTests(PostgresContainer postgres)
{
    [Fact]
    public async Task RunsRegisteredHandlersAtStartAndEveryInterval()
    {
        var connectionString = await postgres.NewDatabaseAsync();

        // A throwing handler registered first leaves the other running, at start and again after one interval.
        var runs = new Runs();
        await using (var app = new PresentkortApp(connectionString,
            new Dictionary<string, string?> { ["Settings:PollerInterval"] = "00:00:00.5" },
            services => services.AddSingleton(runs).AddPollerHandler<ThrowingHandler>().AddPollerHandler<RecordingHandler>()))
        {
            var started = Stopwatch.StartNew();
            _ = app.Services;
            await WaitUntilAsync(() => runs.Times.Count >= 1);
            Assert.True(started.Elapsed < TimeSpan.FromSeconds(5), $"The first pass came {started.Elapsed} after the start");
            await WaitUntilAsync(() => runs.Times.Count >= 2);
            var times = runs.Times.ToArray();
            Assert.True(times[1] - times[0] >= TimeSpan.FromMilliseconds(450), $"The second pass came {times[1] - times[0]} after the first");
            Assert.Contains(app.Logs, line => line.Contains("Poller handler ThrowingHandler failed"));
        }

        // The interval defaults to 15 seconds.
        await using (var app = new PresentkortApp(connectionString, new Dictionary<string, string?> { ["Settings:PollerInterval"] = null }))
        {
            Assert.Equal(TimeSpan.FromSeconds(15), app.Services.GetRequiredService<IOptions<AppSettings>>().Value.PollerInterval);
        }

        // The handler gets now from the injected TimeProvider, and the test trigger runs a pass without waiting.
        var fake = new FakeTimeProvider(new DateTimeOffset(2026, 12, 4, 10, 0, 0, TimeSpan.Zero));
        var fakeRuns = new Runs();
        await using (var app = new PresentkortApp(connectionString, services: services => services
            .AddSingleton<TimeProvider>(fake).AddSingleton(fakeRuns).AddPollerHandler<RecordingHandler>()))
        {
            _ = app.Services;
            await WaitUntilAsync(() => fakeRuns.Nows.Count >= 1);
            Assert.Equal(fake.GetUtcNow(), fakeRuns.Nows.Single());

            fake.Advance(TimeSpan.FromMinutes(5));
            await app.RunPollerPassAsync();
            Assert.Equal([fake.GetUtcNow() - TimeSpan.FromMinutes(5), fake.GetUtcNow()], fakeRuns.Nows.ToArray());
        }
    }

    [Fact]
    public async Task TwoPollersNeverTakeTheSameRow()
    {
        await using var app = new PresentkortApp(await postgres.NewDatabaseAsync());
        var references = new List<string>();
        for (var i = 0; i < 6; i++)
        {
            var account = await app.CreateAccountAsync($"1990010{i}-1234", $"Säljare {i}");
            var reference = await app.StartApplicationAsync(account);
            await app.ChooseOutcomeAsync(reference, RecipientAccountApplicationOutcome.Opened);
            references.Add(reference);
        }

        // Each delivery takes a while, so that the two passes run at the same time.
        app.Webhook.Delay = TimeSpan.FromMilliseconds(100);
        await Task.WhenAll(app.RunPollerPassAsync(), app.RunPollerPassAsync());

        var calls = app.Webhook.Calls.ToArray();
        Assert.Equal(6, calls.Length);
        Assert.All(calls, call => Assert.Equal(HttpStatusCode.OK, call.Status));
        Assert.All(references, reference => Assert.Single(calls, call => call.Body.Contains(reference)));
        Assert.Equal(6, await app.ScalarAsync<long>(
            "SELECT count(*) FROM payment_provider_simulator_message WHERE \"Status\" = 'Delivered' AND \"DeliveryCount\" = 1"));
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        var timeout = Stopwatch.StartNew();
        while (!condition())
        {
            Assert.True(timeout.Elapsed < TimeSpan.FromSeconds(10), "Timed out waiting for the poller");
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }
    }

    private sealed class Runs
    {
        public ConcurrentQueue<DateTimeOffset> Nows { get; } = new();
        public ConcurrentQueue<TimeSpan> Times { get; } = new();
        public Stopwatch Clock { get; } = Stopwatch.StartNew();
    }

    private sealed class RecordingHandler(Runs runs) : IPollerHandler
    {
        public Task RunAsync(DateTimeOffset now, CancellationToken ct)
        {
            runs.Nows.Enqueue(now);
            runs.Times.Enqueue(runs.Clock.Elapsed);
            return Task.CompletedTask;
        }
    }

    private sealed class ThrowingHandler : IPollerHandler
    {
        public Task RunAsync(DateTimeOffset now, CancellationToken ct) => throw new InvalidOperationException("Deliberate failure");
    }
}
