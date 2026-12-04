using HttpStatusCode = System.Net.HttpStatusCode;
using System.Security.Claims;
using Microsoft.Extensions.DependencyInjection;
using Presentkort.Accounts;
using Presentkort.Tests.TestHost;

namespace Presentkort.Tests.Accounts;

/// <summary>The more page renders whatever the timing of the account's queries.</summary>
public sealed class MorePageTests(PostgresContainer postgres)
{
    /// <summary>
    /// Regression: when the account query completed at once and the recipient account query did not, the page rendered
    /// the account without its recipient account and failed with a NullReferenceException.
    /// </summary>
    [Fact]
    public async Task RendersWhenAccountQueryCompletesFirst()
    {
        await using var app = new PresentkortApp(await postgres.NewDatabaseAsync(), services: s =>
        {
            s.AddScoped<AccountsService>();
            s.AddScoped<IAccounts>(sp => new AccountFirst(sp.GetRequiredService<AccountsService>()));
        });
        using var browser = new WebClient(app);
        await browser.LogInAsync("19900101-1234", "Sara Säljare");

        await browser.OpenAsync("/more");

        Assert.Equal(HttpStatusCode.OK, browser.Status);
        Assert.Contains("Ej öppnat", browser.Text);
    }

    /// <summary>The account comes back at once; the recipient account only after the caller has yielded.</summary>
    private sealed class AccountFirst(IAccounts inner) : IAccounts
    {
        /// <summary>Completed without waiting, from the session's claims, as a cached account would be.</summary>
        public Task<CurrentAccount?> GetCurrentAccountAsync(ClaimsPrincipal user, CancellationToken ct = default) =>
            Task.FromResult(Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
                ? new CurrentAccount(id, user.FindFirstValue(ClaimTypes.Name)!, "test@exempel.se", HasPlatformOwnerRole: false)
                : null);

        public async Task<RecipientAccount> GetRecipientAccountAsync(Guid accountId, CancellationToken ct = default)
        {
            await Task.Delay(50, ct);
            return await inner.GetRecipientAccountAsync(accountId, ct);
        }

        public Task<AccountDetails?> GetAccountDetailsAsync(Guid accountId, CancellationToken ct = default) => inner.GetAccountDetailsAsync(accountId, ct);

        public Task<bool> MayPublishAsync(Guid accountId, CancellationToken ct = default) => inner.MayPublishAsync(accountId, ct);

        public Task RecordRecipientAccountApplicationAsync(Guid accountId, string providerReference, CancellationToken ct = default) =>
            inner.RecordRecipientAccountApplicationAsync(accountId, providerReference, ct);

        public Task<bool> ApplyRecipientAccountOutcomeAsync(string providerReference, RecipientAccountOutcome outcome, CancellationToken ct = default) =>
            inner.ApplyRecipientAccountOutcomeAsync(providerReference, outcome, ct);
    }
}
