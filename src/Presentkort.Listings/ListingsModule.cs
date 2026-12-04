using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;
using Presentkort.Shared.Persistence;

namespace Presentkort.Listings;

/// <summary>
/// Listings and the merchant list: the platform owner's merchants, the sellers' listings with the code encrypted and
/// the duplicate check on its HMAC (ADR-005). Knows no other module: the caller checks that a seller may publish.
/// </summary>
public static class ListingsModule
{
    /// <summary>The prefix of the module's tables; the architecture test allows the module only such tables.</summary>
    public const string TablePrefix = "listings_";

    public static IServiceCollection AddListings(this IServiceCollection services)
    {
        services.AddModuleDbContext<ListingsDbContext>(TablePrefix);
        services.AddScoped<IListings, ListingsService>();
        return services;
    }
}

internal sealed class ListingsDbContextFactory : IDesignTimeDbContextFactory<ListingsDbContext>
{
    public ListingsDbContext CreateDbContext(string[] args) =>
        PersistenceRegistration.CreateForDesignTime<ListingsDbContext>(ListingsModule.TablePrefix, (options, unitOfWork) => new(options, unitOfWork));
}
