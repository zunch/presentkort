using Microsoft.Extensions.DependencyInjection;
using Presentkort.Accounts;
using Presentkort.Tests.TestHost;

namespace Presentkort.Tests.Accounts;

/// <summary>The account's recipient account follows its newest application, and only an opened one lets it publish.</summary>
public sealed class RecipientAccountTests(PostgresContainer postgres)
{
    [Fact]
    public async Task StatusFollowsLatestApplication()
    {
        await using var app = new PresentkortApp(await postgres.NewDatabaseAsync());
        var ct = TestContext.Current.CancellationToken;
        await using var scope = app.Services.CreateAsyncScope();
        var accounts = scope.ServiceProvider.GetRequiredService<IAccounts>();

        // Applied, then opened.
        var sara = await app.CreateAccountAsync("19900101-1234", "Sara Säljare");
        await IsAsync(RecipientAccountStatus.None, null, mayPublish: false);
        await accounts.RecordRecipientAccountApplicationAsync(sara, "ref-1", ct);
        await IsAsync(RecipientAccountStatus.Applied, "ref-1", mayPublish: false);
        Assert.True(await accounts.ApplyRecipientAccountOutcomeAsync("ref-1", RecipientAccountOutcome.Opened, ct));
        await IsAsync(RecipientAccountStatus.Opened, "ref-1", mayPublish: true);
        Assert.False(await accounts.ApplyRecipientAccountOutcomeAsync("ref-1", RecipientAccountOutcome.Denied, ct));
        await IsAsync(RecipientAccountStatus.Opened, "ref-1", mayPublish: true);

        // Denied, then a new application: an outcome for the older one changes nothing.
        var karl = await app.CreateAccountAsync("19851212-5678", "Karl Köpare");
        await accounts.RecordRecipientAccountApplicationAsync(karl, "ref-2", ct);
        Assert.True(await accounts.ApplyRecipientAccountOutcomeAsync("ref-2", RecipientAccountOutcome.Denied, ct));
        Assert.Equal(new RecipientAccount(RecipientAccountStatus.Denied, "ref-2"), await accounts.GetRecipientAccountAsync(karl, ct));
        Assert.False(await accounts.MayPublishAsync(karl, ct));
        await accounts.RecordRecipientAccountApplicationAsync(karl, "ref-3", ct);
        Assert.False(await accounts.ApplyRecipientAccountOutcomeAsync("ref-2", RecipientAccountOutcome.Opened, ct));
        Assert.False(await accounts.ApplyRecipientAccountOutcomeAsync("ref-2", RecipientAccountOutcome.Denied, ct));
        Assert.Equal(new RecipientAccount(RecipientAccountStatus.Applied, "ref-3"), await accounts.GetRecipientAccountAsync(karl, ct));
        Assert.False(await accounts.MayPublishAsync(karl, ct));

        // A cancelled application leaves no recipient account.
        Assert.True(await accounts.ApplyRecipientAccountOutcomeAsync("ref-3", RecipientAccountOutcome.Cancelled, ct));
        Assert.Equal(RecipientAccountStatus.None, (await accounts.GetRecipientAccountAsync(karl, ct)).Status);
        Assert.False(await accounts.MayPublishAsync(karl, ct));
        Assert.False(await accounts.ApplyRecipientAccountOutcomeAsync("ref-3", RecipientAccountOutcome.Opened, ct));
        Assert.Equal(RecipientAccountStatus.None, (await accounts.GetRecipientAccountAsync(karl, ct)).Status);

        // Two open applications, as after a double submit: only the newest takes an outcome.
        var petra = await app.CreateAccountAsync("19700101-0000", "Petra Plattform");
        await accounts.RecordRecipientAccountApplicationAsync(petra, "ref-4", ct);
        await accounts.RecordRecipientAccountApplicationAsync(petra, "ref-5", ct);
        Assert.False(await accounts.ApplyRecipientAccountOutcomeAsync("ref-4", RecipientAccountOutcome.Opened, ct));
        Assert.Equal(new RecipientAccount(RecipientAccountStatus.Applied, "ref-5"), await accounts.GetRecipientAccountAsync(petra, ct));
        Assert.True(await accounts.ApplyRecipientAccountOutcomeAsync("ref-5", RecipientAccountOutcome.Opened, ct));
        Assert.True(await accounts.MayPublishAsync(petra, ct));

        Assert.False(await accounts.ApplyRecipientAccountOutcomeAsync("unknown", RecipientAccountOutcome.Opened, ct));

        async Task IsAsync(RecipientAccountStatus status, string? reference, bool mayPublish)
        {
            Assert.Equal(new RecipientAccount(status, reference), await accounts.GetRecipientAccountAsync(sara, ct));
            Assert.Equal(mayPublish, await accounts.MayPublishAsync(sara, ct));
        }
    }
}
