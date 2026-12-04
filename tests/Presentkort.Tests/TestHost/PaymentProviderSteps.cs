using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Presentkort.Accounts;
using Presentkort.PaymentProvider;
using Presentkort.Simulators.PaymentProvider;

namespace Presentkort.Tests.TestHost;

/// <summary>The steps of an application for a recipient account through the modules' functions, and the poller's pass on demand.</summary>
internal static class PaymentProviderSteps
{
    /// <summary>Runs one poller pass now, without waiting for the interval.</summary>
    public static Task RunPollerPassAsync(this PresentkortApp app) =>
        app.Services.GetRequiredService<Shared.Polling.Poller>().RunPassAsync(TestContext.Current.CancellationToken);

    public static async Task<Guid> CreateAccountAsync(this PresentkortApp app, string personalIdentityNumber, string name)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var account = await scope.ServiceProvider.GetRequiredService<AccountRepository>()
            .FindOrCreateAsync(personalIdentityNumber, name, TestContext.Current.CancellationToken);
        return account.Id;
    }

    /// <summary>Starts an application through the anti-corruption layer and gives the provider's reference.</summary>
    public static async Task<string> StartApplicationAsync(this PresentkortApp app, Guid accountId, string name = "Sara Säljare")
    {
        await using var scope = app.Services.CreateAsyncScope();
        var ct = TestContext.Current.CancellationToken;
        await scope.ServiceProvider.GetRequiredService<IPaymentProvider>()
            .StartRecipientAccountApplicationAsync(accountId, name, "/recipient-account", ct);
        return (await scope.ServiceProvider.GetRequiredService<IAccounts>().GetRecipientAccountAsync(accountId, ct)).ProviderReference!;
    }

    /// <summary>The tester's choice in the simulator, which queues the outcome's message.</summary>
    public static async Task ChooseOutcomeAsync(
        this PresentkortApp app, string reference, RecipientAccountApplicationOutcome outcome, string bankAccount = "8327-9, 123 456 789-0")
    {
        await using var scope = app.Services.CreateAsyncScope();
        Assert.True(await scope.ServiceProvider.GetRequiredService<PaymentProviderSimulator>()
            .CompleteApplicationAsync(Guid.Parse(reference), outcome, bankAccount, TestContext.Current.CancellationToken));
    }

    public static async Task<RecipientAccount> RecipientAccountAsync(this PresentkortApp app, Guid accountId)
    {
        await using var scope = app.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IAccounts>().GetRecipientAccountAsync(accountId, TestContext.Current.CancellationToken);
    }

    public static async Task<bool> MayPublishAsync(this PresentkortApp app, Guid accountId)
    {
        await using var scope = app.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IAccounts>().MayPublishAsync(accountId, TestContext.Current.CancellationToken);
    }

    /// <summary>Posts a message in the payment provider's format to the platform's webhook.</summary>
    public static Task<HttpResponseMessage> PostMessageAsync(this HttpClient client, Guid id, string type, string reference) =>
        client.PostAsJsonAsync(PaymentProviderModule.WebhookPath,
            new { id, type, reference, created = DateTimeOffset.UtcNow }, TestContext.Current.CancellationToken);
}
