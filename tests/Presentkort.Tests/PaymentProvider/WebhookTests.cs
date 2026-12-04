using System.Net;
using Presentkort.Accounts;
using Presentkort.Tests.TestHost;

namespace Presentkort.Tests.PaymentProvider;

/// <summary>The anti-corruption layer's webhook processes each message once and only for the newest application.</summary>
public sealed class WebhookTests(PostgresContainer postgres)
{
    private const string Opened = "recipient_account.opened";
    private const string Denied = "recipient_account.denied";

    [Fact]
    public async Task SameMessageTwiceIsProcessedOnce()
    {
        await using var app = new PresentkortApp(await postgres.NewDatabaseAsync());
        using var client = app.CreateClient();

        // Sequential repeats.
        var sara = await app.CreateAccountAsync("19900101-1234", "Sara Säljare");
        var saraReference = await app.StartApplicationAsync(sara);
        var first = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.OK, (await client.PostMessageAsync(first, Opened, saraReference)).StatusCode);
        var decidedAt = await DecidedAtAsync(app, saraReference);
        Assert.Equal(HttpStatusCode.OK, (await client.PostMessageAsync(first, Opened, saraReference)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostMessageAsync(first, Opened, saraReference)).StatusCode);

        Assert.Equal(new RecipientAccount(RecipientAccountStatus.Opened, saraReference), await app.RecipientAccountAsync(sara));
        Assert.Equal(decidedAt, await DecidedAtAsync(app, saraReference));
        Assert.Equal(1, await ProcessedAsync(app, first));
        Assert.Equal(2, AlreadyProcessed(app, first));

        // Concurrent repeats.
        var karl = await app.CreateAccountAsync("19851212-5678", "Karl Köpare");
        var karlReference = await app.StartApplicationAsync(karl, "Karl Köpare");
        var second = Guid.NewGuid();
        var responses = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => client.PostMessageAsync(second, Denied, karlReference)));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Equal(new RecipientAccount(RecipientAccountStatus.Denied, karlReference), await app.RecipientAccountAsync(karl));
        Assert.Equal(1, await ProcessedAsync(app, second));
        Assert.Equal(1, AlreadyProcessed(app, second));
        Assert.Equal(2L, await app.ScalarAsync<long>("SELECT count(*) FROM accounts_recipient_account_application"));
    }

    [Fact]
    public async Task MessageForOlderApplicationIsIgnored()
    {
        await using var app = new PresentkortApp(await postgres.NewDatabaseAsync());
        using var client = app.CreateClient();
        var sara = await app.CreateAccountAsync("19900101-1234", "Sara Säljare");

        var firstReference = await app.StartApplicationAsync(sara);
        var denied = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.OK, (await client.PostMessageAsync(denied, Denied, firstReference)).StatusCode);
        Assert.Equal(RecipientAccountStatus.Denied, (await app.RecipientAccountAsync(sara)).Status);

        var newReference = await app.StartApplicationAsync(sara);
        Assert.Equal(HttpStatusCode.OK, (await client.PostMessageAsync(denied, Denied, firstReference)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostMessageAsync(Guid.NewGuid(), Opened, firstReference)).StatusCode);

        Assert.Equal(new RecipientAccount(RecipientAccountStatus.Applied, newReference), await app.RecipientAccountAsync(sara));
        Assert.False(await app.MayPublishAsync(sara));
    }

    [Fact]
    public async Task InvalidMessageRejectedAndUnknownReferenceAcknowledged()
    {
        await using var app = new PresentkortApp(await postgres.NewDatabaseAsync());
        using var client = app.CreateClient();
        var sara = await app.CreateAccountAsync("19900101-1234", "Sara Säljare");
        var reference = await app.StartApplicationAsync(sara);
        var ct = TestContext.Current.CancellationToken;

        string[] invalid =
        [
            "not a message",
            "{}",
            $$"""{"id":"{{Guid.NewGuid()}}","type":"recipient_account.opened"}""",
            $$"""{"id":"{{Guid.NewGuid()}}","type":"something.else","reference":"{{reference}}"}""",
            $$"""{"id":"not-a-guid","type":"recipient_account.opened","reference":"{{reference}}"}""",
        ];
        foreach (var body in invalid)
        {
            var response = await client.PostAsync("/payment-provider/webhook", new StringContent(body, System.Text.Encoding.UTF8, "application/json"), ct);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        var unknown = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.OK, (await client.PostMessageAsync(unknown, Opened, "no-such-application")).StatusCode);

        Assert.Equal(new RecipientAccount(RecipientAccountStatus.Applied, reference), await app.RecipientAccountAsync(sara));
        Assert.Equal(1L, await app.ScalarAsync<long>("SELECT count(*) FROM payment_provider_processed_message"));
        Assert.Equal(1, await ProcessedAsync(app, unknown));
    }

    private static async Task<int> ProcessedAsync(PresentkortApp app, Guid id) =>
        (int)await app.ScalarAsync<long>("SELECT count(*) FROM payment_provider_processed_message WHERE \"MessageId\" = @p", id);

    private static int AlreadyProcessed(PresentkortApp app, Guid id) =>
        app.Logs.Count(line => line.Contains($"Message {id} was already processed"));

    private static Task<DateTime?> DecidedAtAsync(PresentkortApp app, string reference) =>
        app.ScalarAsync<DateTime?>("SELECT \"DecidedAt\" FROM accounts_recipient_account_application WHERE \"ProviderReference\" = @p", reference);
}
