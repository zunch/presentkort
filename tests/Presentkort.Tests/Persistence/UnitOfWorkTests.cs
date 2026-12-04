using Microsoft.Extensions.DependencyInjection;
using Presentkort.Accounts;
using Presentkort.Shared.Persistence;
using Presentkort.Simulators.BankId;
using Presentkort.Tests.TestHost;

namespace Presentkort.Tests.Persistence;

/// <summary>SC02: changes through two modules' persistence in one unit of work commit and roll back together.</summary>
public sealed class UnitOfWorkTests(PostgresContainer postgres)
{
    [Fact]
    public async Task ChangesFromTwoModulesCommitAndRollBackTogether()
    {
        await using var app = new PresentkortApp(await postgres.NewDatabaseAsync());
        var ct = TestContext.Current.CancellationToken;

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var unitOfWork = scope.ServiceProvider.GetRequiredService<UnitOfWork>();
            await Assert.ThrowsAsync<DeliberateFailure>(() => unitOfWork.RunAsync(async t =>
            {
                await ChangeBothModules(scope.ServiceProvider, "19700101-0001", t);
                throw new DeliberateFailure();
            }, ct));
        }

        Assert.Equal(0, await app.CountAccountsAsync("19700101-0001"));
        Assert.Equal(0, await CountOrdersAsync(app));

        await using (var scope = app.Services.CreateAsyncScope())
        {
            var unitOfWork = scope.ServiceProvider.GetRequiredService<UnitOfWork>();
            await unitOfWork.RunAsync(t => ChangeBothModules(scope.ServiceProvider, "19700101-0002", t), ct);
        }

        Assert.Equal(1, await app.CountAccountsAsync("19700101-0002"));
        Assert.Equal(1, await CountOrdersAsync(app));
    }

    private static async Task ChangeBothModules(IServiceProvider services, string personalIdentityNumber, CancellationToken ct)
    {
        await services.GetRequiredService<AccountRepository>().FindOrCreateAsync(personalIdentityNumber, "Test Testsson", ct);
        await services.GetRequiredService<IBankIdSimulator>().StartOrderAsync("/accounts/bankid/return", ct);
    }

    private static Task<long> CountOrdersAsync(PresentkortApp app) =>
        app.ScalarAsync<long>("SELECT count(*) FROM bankid_simulator_order");

    private sealed class DeliberateFailure : Exception;
}
