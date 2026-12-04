using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using Presentkort.Shared.Persistence;

namespace Presentkort.PaymentProvider;

/// <summary>
/// The anti-corruption layer towards the payment provider (ADR-010): starts applications through the provider's
/// onboarding function and translates the provider's messages, received on the webhook, into the Accounts module's
/// functions. In test mode the provider is the payment provider simulator; going live replaces only this layer.
/// </summary>
public static class PaymentProviderModule
{
    /// <summary>The prefix of the module's tables; the architecture test allows the module only such tables.</summary>
    public const string TablePrefix = "payment_provider_";

    public const string WebhookPath = "/payment-provider/webhook";

    public static IServiceCollection AddPaymentProvider(this IServiceCollection services)
    {
        services.AddModuleDbContext<PaymentProviderDbContext>(TablePrefix);
        services.AddScoped<IPaymentProvider, PaymentProviderAntiCorruptionLayer>();
        services.AddScoped<ProviderMessageWebhook>();
        return services;
    }

    /// <summary>The webhook the payment provider posts its messages to. It takes no browser form, so it has no antiforgery check (ADR-006).</summary>
    public static IEndpointRouteBuilder MapPaymentProvider(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost(WebhookPath, (HttpRequest request, ProviderMessageWebhook webhook) => webhook.ReceiveAsync(request))
            .DisableAntiforgery();
        return endpoints;
    }
}

internal sealed class PaymentProviderDbContextFactory : IDesignTimeDbContextFactory<PaymentProviderDbContext>
{
    public PaymentProviderDbContext CreateDbContext(string[] args) =>
        PersistenceRegistration.CreateForDesignTime<PaymentProviderDbContext>(PaymentProviderModule.TablePrefix, (options, unitOfWork) => new(options, unitOfWork));
}
