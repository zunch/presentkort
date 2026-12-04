using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using Presentkort.Shared.Persistence;
using Presentkort.Shared.Polling;

namespace Presentkort.Simulators.PaymentProvider;

/// <summary>
/// The simulator of the payment provider's marketplace solution: the tester chooses the outcome on its pages, and
/// its messages reach the platform afterwards, by HTTP to the platform's webhook, and can be sent again (ADR-006).
/// </summary>
public static class PaymentProviderSimulatorModule
{
    /// <summary>The prefix of the module's tables; the architecture test allows the module only such tables.</summary>
    public const string TablePrefix = "payment_provider_simulator_";

    /// <summary>The named HttpClient that delivers messages to <c>PaymentProviderSimulator:WebhookUrl</c>.</summary>
    public const string WebhookClient = "PaymentProviderSimulator.Webhook";

    public static IServiceCollection AddPaymentProviderSimulator(this IServiceCollection services)
    {
        services.AddModuleDbContext<PaymentProviderSimulatorDbContext>(TablePrefix);
        services.AddScoped<PaymentProviderSimulator>();
        services.AddScoped<IPaymentProviderSimulator>(sp => sp.GetRequiredService<PaymentProviderSimulator>());

        services.AddOptions<PaymentProviderSimulatorOptions>()
            .BindConfiguration(PaymentProviderSimulatorOptions.Section)
            .Validate(o => o.WebhookUri is not null,
                $"{PaymentProviderSimulatorOptions.WebhookUrlKey} is missing from the environment's settings or is not an absolute http or https address.")
            .ValidateOnStart();
        services.AddHttpClient(WebhookClient, client => client.Timeout = TimeSpan.FromSeconds(10));
        services.AddPollerHandler<ProviderMessageDelivery>();
        return services;
    }
}

internal sealed class PaymentProviderSimulatorDbContextFactory : IDesignTimeDbContextFactory<PaymentProviderSimulatorDbContext>
{
    public PaymentProviderSimulatorDbContext CreateDbContext(string[] args) =>
        PersistenceRegistration.CreateForDesignTime<PaymentProviderSimulatorDbContext>(
            PaymentProviderSimulatorModule.TablePrefix, (options, unitOfWork) => new(options, unitOfWork));
}
