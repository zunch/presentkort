using System.Security.Claims;
using Microsoft.Extensions.DependencyInjection;
using Presentkort.Accounts;
using Presentkort.Accounts.Login;
using Presentkort.Tests.TestHost;

namespace Presentkort.Tests.Accounts;

/// <summary>The Accounts module's public functions that later modules build on.</summary>
public sealed class AccountFunctionsTests(PostgresContainer postgres)
{
    [Fact]
    public async Task CurrentAccountAndAccountById()
    {
        await using var app = new PresentkortApp(await postgres.NewDatabaseAsync());
        var ct = TestContext.Current.CancellationToken;
        await using var scope = app.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<AccountRepository>();
        var accounts = scope.ServiceProvider.GetRequiredService<IAccounts>();

        var account = await repository.FindOrCreateAsync("19900101-1234", "Sara Säljare", ct);
        await repository.SaveEmailAsync(account.Id, "sara@exempel.se", ct);
        account.Email = "sara@exempel.se";

        Assert.Equal(
            new CurrentAccount(account.Id, "Sara Säljare", "sara@exempel.se", HasPlatformOwnerRole: false),
            await accounts.GetCurrentAccountAsync(Session.CreatePrincipal(account, platformOwnerRole: false), ct));
        Assert.Equal(
            new CurrentAccount(account.Id, "Sara Säljare", "sara@exempel.se", HasPlatformOwnerRole: true),
            await accounts.GetCurrentAccountAsync(Session.CreatePrincipal(account, platformOwnerRole: true), ct));
        Assert.Null(await accounts.GetCurrentAccountAsync(new ClaimsPrincipal(new ClaimsIdentity()), ct));

        Assert.Equal(new AccountDetails(account.Id, "Sara Säljare", "sara@exempel.se"), await accounts.GetAccountDetailsAsync(account.Id, ct));
        Assert.Null(await accounts.GetAccountDetailsAsync(Guid.NewGuid(), ct));
    }
}
